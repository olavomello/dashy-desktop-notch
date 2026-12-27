<#
.SYNOPSIS
Installs or removes Dashy for the current Windows user. No administrator rights needed.

.DESCRIPTION
Builds the app and copies it to the destination, with a Start menu shortcut. Run it again to update.
Settings, tasks and the calendar link live in another folder and are never touched.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts\install.ps1

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts\install.ps1 -Uninstall
#>
param(
    [string]$Destination = (Join-Path $env:LOCALAPPDATA 'Programs\Dashy'),
    [string]$ShortcutFolder = [Environment]::GetFolderPath('Programs'),
    [string]$Dotnet = $(if ($env:DASHY_DOTNET) { $env:DASHY_DOTNET } else { 'dotnet' }),
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$Destination = [IO.Path]::GetFullPath($Destination).TrimEnd('\')
$exe = Join-Path $Destination 'Dashy.exe'
$old = "$Destination.old"
$shortcut = Join-Path $ShortcutFolder 'Dashy.lnk'
# Proves that a folder was made by this script, so nothing else is ever deleted.
$marker = Join-Path $Destination '.dashy-install'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

function Assert-NotRunning {
    if (Get-Process -Name Dashy -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) {
        throw 'Dashy is running. Close it from the tray icon and try again.'
    }
}

function Assert-OwnFolder {
    if ((Test-Path $Destination) -and -not (Test-Path $marker) -and (Get-ChildItem $Destination -Force)) {
        throw "The folder $Destination has other files. Choose an empty one."
    }
}

# A connected agent may be running Dashy.Hook.exe for a moment. The folder can be moved away even so, and what is
# in use is removed when it is free.
function Move-InstalledFolder {
    if (Test-Path $old) {
        Remove-OldFolder
        if (Test-Path $old) {
            throw 'Nothing was changed.'
        }
    }

    Move-Item $Destination $old
}

function Remove-OldFolder {
    if (-not (Test-Path (Join-Path $old '.dashy-install'))) {
        throw "The folder $old is in the way. Remove it and try again."
    }

    for ($try = 1; $try -le 20; $try++) {
        try {
            # The marker goes last, so a folder left behind is still known as ours.
            Get-ChildItem $old -Force | Where-Object Name -ne '.dashy-install' | Remove-Item -Recurse -Force
            Remove-Item $old -Recurse -Force
            return
        }
        catch {
            Start-Sleep -Milliseconds 500
        }
    }

    Write-Warning "Some files in $old are still in use. Close your agents and run this again."
}

function Install-App {
    $project = Join-Path $PSScriptRoot '..\src\Dashy.App\Dashy.App.csproj'
    $build = "$Destination.new"
    if (Test-Path $build) {
        throw "The folder $build is in the way. Remove it and try again."
    }

    try {
        & $Dotnet publish $project --configuration Release --runtime win-x64 --no-self-contained --output $build --nologo
        if ($LASTEXITCODE -ne 0) {
            throw 'The build failed. Nothing was installed.'
        }

        New-Item -ItemType File -Path (Join-Path $build '.dashy-install') | Out-Null
        if (Test-Path $Destination) {
            Move-InstalledFolder
        }

        Move-Item $build $Destination
    }
    finally {
        if (Test-Path $build) {
            Remove-Item $build -Recurse -Force
        }
    }

    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    $link.TargetPath = $exe
    $link.WorkingDirectory = $Destination
    $link.Save()
    if (Test-Path $old) {
        Remove-OldFolder
    }

    Write-Output "Installed in $Destination. Open Dashy from the Start menu."
}

function Uninstall-App {
    if (-not (Test-Path $marker)) {
        throw "There is no installation in $Destination."
    }

    # Takes Dashy out of the settings of the connected agents.
    Start-Process $exe -ArgumentList 'agent-disconnect' -Wait

    $startup = (Get-ItemProperty $runKey -Name Dashy -ErrorAction SilentlyContinue).Dashy
    if ($startup -eq "`"$exe`"") {
        Remove-ItemProperty $runKey -Name Dashy
    }

    if (Test-Path $shortcut) {
        Remove-Item $shortcut
    }

    Move-InstalledFolder
    Remove-OldFolder
    Write-Output "Removed. Your settings and tasks are still in $(Join-Path $env:APPDATA 'Dashy')."
}

Assert-NotRunning
if ($Uninstall) {
    Uninstall-App
}
else {
    Assert-OwnFolder
    Install-App
}
