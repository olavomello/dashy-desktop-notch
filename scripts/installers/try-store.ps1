<#
.SYNOPSIS
Installs, opens, uses and removes Dashy as the Microsoft Store does, and takes pictures of the screen.

.DESCRIPTION
Made for CI. It makes Windows trust a certificate of its own, so never run it on a computer that somebody uses.
#>
param(
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Pictures
)

$ErrorActionPreference = 'Stop'
if (-not $env:CI) {
    throw 'Only for CI.'
}

$identity = Get-Content (Join-Path $PSScriptRoot 'store\identity.json') -Raw | ConvertFrom-Json
$alias = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\Dashy.Hook.exe'
$Pictures = (New-Item -ItemType Directory -Force $Pictures).FullName
$Package = (Resolve-Path $Package).Path
Add-Type -AssemblyName System.Windows.Forms, System.Drawing

function Assert($Condition, $Message) {
    if (-not $Condition) {
        throw "FAILED: $Message"
    }
}

function Save-Picture($Name) {
    $area = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $picture = New-Object Drawing.Bitmap $area.Width, $area.Height
    try {
        [Drawing.Graphics]::FromImage($picture).CopyFromScreen($area.Location, [Drawing.Point]::Empty, $area.Size)
        $picture.Save((Join-Path $Pictures "$Name.png"))
    }
    catch {
        Write-Output "No picture: $_"
    }
}

# Runs with the identity of the package, as Dashy itself does, and returns what it says.
function Invoke-Inside($Name, $Script) {
    $said = Join-Path $Pictures "$Name.txt"
    $file = Join-Path $env:TEMP "$Name.ps1"
    Set-Content $file "`$ErrorActionPreference = 'Stop'; try { `$said = & { $Script } } catch { `$said = `"ERROR `$_`" }; [IO.File]::WriteAllText('$said', `"`$said`")"
    Invoke-CommandInDesktopPackage -PackageFamilyName $family -AppId Dashy -Command powershell.exe -Args "-NoProfile -ExecutionPolicy Bypass -File `"$file`""
    foreach ($i in 1..40) {
        if (Test-Path $said) { break }
        Start-Sleep -Milliseconds 500
    }

    Start-Sleep -Milliseconds 300
    return Get-Content $said -Raw
}

# The Store signs the package. Here a certificate made for this moment does it.
$certificate = New-SelfSignedCertificate -Type Custom -Subject $identity.Publisher -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My -TextExtension '2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}'
$public = Join-Path $env:TEMP 'dashy-test.cer'
Export-Certificate -Cert $certificate -FilePath $public | Out-Null
Import-Certificate $public -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
$signed = Join-Path $env:TEMP 'Dashy-Store-signed.msix'
Copy-Item $Package $signed -Force
$signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\signtool.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
& $signtool.FullName sign /fd SHA256 /sha1 $certificate.Thumbprint $signed | Out-Host
Assert ($LASTEXITCODE -eq 0) 'It could not be signed.'

Add-AppxPackage $signed
$installed = Get-AppxPackage -Name $identity.Name
Assert $installed 'It was not installed.'
$family = $installed.PackageFamilyName
Assert (Get-Item $alias -Force -ErrorAction SilentlyContinue) 'Agents cannot find the program they call.'

Start-Process "shell:AppsFolder\$family!Dashy"
Start-Sleep 12
$dashy = Get-Process -Name Dashy -ErrorAction SilentlyContinue
Assert $dashy 'It closed by itself.'
Assert ($dashy.Path -like "$($installed.InstallLocation)\*") 'Another copy opened.'
Save-Picture 'store-1-closed'

# What only works with what the package declares.
$startup = Invoke-Inside 'store-startup' '
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $null = [Windows.ApplicationModel.StartupTask, Windows.ApplicationModel, ContentType = WindowsRuntime]
    $asTask = ([WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq "AsTask" -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq "IAsyncOperation``1" })[0]
    $wait = { param($operation, $type) $task = $asTask.MakeGenericMethod($type).Invoke($null, @($operation)); $null = $task.Wait(10000); $task.Result }
    $task = & $wait ([Windows.ApplicationModel.StartupTask]::GetAsync("DashyStartup")) ([Windows.ApplicationModel.StartupTask])
    $before = $task.State
    $after = & $wait ($task.RequestEnableAsync()) ([Windows.ApplicationModel.StartupTaskState])
    $task.Disable()
    "$before $after $($task.State)"'
Write-Output "Start with Windows: $startup"
Assert ($startup -eq 'Disabled Enabled Disabled') 'It cannot start with Windows.'

$media = Invoke-Inside 'store-media' '
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $manager = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType = WindowsRuntime]
    $asTask = ([WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq "AsTask" -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq "IAsyncOperation``1" })[0]
    $task = $asTask.MakeGenericMethod($manager).Invoke($null, @($manager::RequestAsync()))
    $null = $task.Wait(10000)
    "$($task.Status)"'
Write-Output "Music: $media"

# An agent asks for permission, from outside the package. It waits for the user, so Dashy got it.
$request = Join-Path $env:TEMP 'request.json'
[IO.File]::WriteAllText($request, '{"hook_event_name":"PermissionRequest","session_id":"try","cwd":"C:\\work\\sample","tool_name":"Bash","tool_input":{"command":"echo hello"}}')
$bash = 'C:\Program Files\Git\bin\bash.exe'
$ways = [ordered]@{
    'cmd' = 'cmd.exe', "/d /c `"`"$alias`" claude < `"$request`"`""
    'bash' = $bash, "-c `"'$($alias -replace '\\', '/')' claude < '$($request -replace '\\', '/')'`""
}
foreach ($way in $ways.Keys) {
    if ($way -eq 'bash') {
        # Here everything runs as an administrator, and then what Bash starts belongs to the user and the rest to the
        # administrators. Dashy only talks to its own user, so it has to start from Bash too.
        Get-Process -Name Dashy | Stop-Process -Force
        Start-Sleep 2
        Start-Process $bash -ArgumentList "-c `"'$($installed.InstallLocation -replace '\\', '/')/Dashy.exe'`"" -WindowStyle Hidden
        Start-Sleep 10
    }

    $said = Join-Path $Pictures "store-agent-$way"
    $asking = Start-Process $ways[$way][0] -ArgumentList $ways[$way][1] -PassThru -WindowStyle Hidden -RedirectStandardError "$said.txt"
    $null = $asking.Handle
    Start-Sleep 5
    Save-Picture "store-2-agent-$way"
    if ($asking.HasExited) {
        Write-Output "$($ways[$way]) ended with $($asking.ExitCode)."
        Get-Content "$said.txt" | Write-Output
        Assert $false "Dashy did not get what an agent asked through $way."
    }

    Write-Output "Asked through ${way}: Dashy got it."
    taskkill /PID $asking.Id /T /F | Out-Null
    Start-Sleep 3
}

Assert (Get-Process -Name Dashy -ErrorAction SilentlyContinue) 'It closed while in use.'
$log = Join-Path $env:LOCALAPPDATA "Packages\$family\LocalCache\Roaming\Dashy\dashy.log"
if (Test-Path $log) {
    Write-Output 'Problems it wrote down:'
    Get-Content $log
}

Assert ($media -eq 'RanToCompletion') 'The music card has no access.'
Remove-AppxPackage $installed.PackageFullName
Start-Sleep 3
Assert (-not (Get-Process -Name Dashy -ErrorAction SilentlyContinue)) 'It was removed while running.'
Assert (-not (Get-Item $alias -Force -ErrorAction SilentlyContinue)) 'The program that agents call was left behind.'
Write-Output 'All good.'
