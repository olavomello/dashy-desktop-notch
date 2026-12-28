<#
.SYNOPSIS
Installs, opens, updates and removes Dashy with its setup program, and takes pictures of the screen.

.DESCRIPTION
Made for CI. It uses the real place of the installation, so it refuses to run over an existing one.
#>
param(
    [Parameter(Mandatory)][string]$Setup,
    [Parameter(Mandatory)][string]$Pictures
)

$ErrorActionPreference = 'Stop'
$folder = Join-Path $env:LOCALAPPDATA 'Programs\Dashy'
$exe = Join-Path $folder 'Dashy.exe'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Dashy.lnk'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$Pictures = (New-Item -ItemType Directory -Force $Pictures).FullName
Add-Type -AssemblyName System.Windows.Forms, System.Drawing

function Assert($Condition, $Message) {
    if (-not $Condition) {
        throw "FAILED: $Message"
    }
}

function Invoke-Setup($Program, $Log) {
    $process = Start-Process $Program -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$(Join-Path $Pictures $Log)`"" -PassThru -Wait
    Assert ($process.ExitCode -eq 0) "$Program ended with $($process.ExitCode)."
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

function Get-Dashy {
    Get-Process -Name Dashy -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
}

Assert (-not (Test-Path $folder)) "There is already an installation in $folder."

# What people see. It stops there, and the silent one goes on.
$window = Start-Process $Setup -PassThru
Start-Sleep 6
Save-Picture '0-setup'
taskkill /PID $window.Id /T /F | Out-Null
Invoke-Setup $Setup 'install.log'
Assert (Test-Path $exe) 'The program is not there.'
Assert (Test-Path $shortcut) 'The shortcut is not there.'
Assert (Test-Path (Join-Path $folder 'hostfxr.dll')) 'It needs .NET on the computer.'

Start-Process $exe
Start-Sleep 10
Assert (Get-Dashy) 'It closed by itself.'
Save-Picture '1-closed'
$middle = [Windows.Forms.Screen]::PrimaryScreen.Bounds.Width / 2
foreach ($y in 30, 20, 10, 6) {
    [Windows.Forms.Cursor]::Position = New-Object Drawing.Point $middle, $y
    Start-Sleep -Milliseconds 100
}

Start-Sleep 2
Save-Picture '2-open'
Assert (Get-Dashy) 'It closed while in use.'

# An update with Dashy open.
Invoke-Setup $Setup 'update.log'
Assert (-not (Get-Dashy)) 'The update left the old version running.'
Start-Process $exe
Start-Sleep 5
$old = Get-Dashy
Assert $old 'It does not open after an update.'

# The same, as Dashy updates itself. See SetupInstaller.cs.
$process = Start-Process $Setup -ArgumentList '/SILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/NOCANCEL', '/OPEN=1' -PassThru
$process.WaitForExit()
Assert ($process.ExitCode -eq 0) "The update by itself ended with $($process.ExitCode)."
Start-Sleep 5
$new = Get-Dashy
Assert ($new -and $new.Id -ne $old.Id) 'It does not open by itself after an update.'

# It leaves nothing behind, even when open and set to start with Windows.
if (-not (Test-Path $runKey)) {
    New-Item $runKey | Out-Null
}

Set-ItemProperty $runKey -Name Dashy -Value "`"$exe`""
Invoke-Setup (Join-Path $folder 'unins000.exe') 'remove.log'
Start-Sleep 5
Assert (-not (Get-Dashy)) 'It was removed while running.'
Assert (-not (Test-Path $exe)) 'It was not removed.'
Assert (-not (Test-Path $shortcut)) 'The shortcut was left behind.'
Assert (-not (Get-ItemProperty $runKey -Name Dashy -ErrorAction SilentlyContinue)) 'It would still start with Windows.'
Get-ChildItem $folder -Recurse -ErrorAction SilentlyContinue | ForEach-Object { Write-Output "Left behind: $($_.FullName)" }
Assert (-not (Test-Path $folder)) 'The folder was left behind.'
Write-Output 'All good.'
