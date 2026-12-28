<#
.SYNOPSIS
Makes Dashy-Windows-Setup.exe. People who install it do not need .NET.

.DESCRIPTION
Needs Inno Setup 6 (https://jrsoftware.org/isinfo.php), already there on the Windows computers of GitHub Actions.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts\installers\windows.ps1 -Output dist
#>
param(
    [Parameter(Mandatory)][string]$Output,
    [string]$Dotnet = $(if ($env:DASHY_DOTNET) { $env:DASHY_DOTNET } else { 'dotnet' }),
    [string]$InnoSetup = (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$version = (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
$app = Join-Path ([IO.Path]::GetTempPath()) "dashy-setup-$([guid]::NewGuid().ToString('N'))"

try {
    & $Dotnet publish (Join-Path $root 'src\Dashy.App\Dashy.App.csproj') --configuration Release --runtime win-x64 --self-contained --output $app --nologo "-p:Version=$version"
    if ($LASTEXITCODE -ne 0) {
        throw 'The build failed.'
    }

    & $InnoSetup /Qp "/DVersion=$version" "/DRoot=$root" "/DApp=$app" "/DOutput=$Output" (Join-Path $PSScriptRoot 'dashy.iss')
    if ($LASTEXITCODE -ne 0) {
        throw 'Inno Setup failed.'
    }
}
finally {
    if (Test-Path $app) {
        Remove-Item $app -Recurse -Force
    }
}
