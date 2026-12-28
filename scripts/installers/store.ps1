<#
.SYNOPSIS
Makes Dashy-Store.msix, the package to send to the Microsoft Store.

.DESCRIPTION
It is not signed, so it does not open by itself: the Store signs it. The names in store\identity.json come from Partner
Center, in Product identity. Needs the Windows SDK, already there on the Windows computers of GitHub Actions.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts\installers\store.ps1 -Output dist
#>
param(
    [Parameter(Mandatory)][string]$Output,
    [string]$Dotnet = $(if ($env:DASHY_DOTNET) { $env:DASHY_DOTNET } else { 'dotnet' })
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$version = (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
$identity = Get-Content (Join-Path $PSScriptRoot 'store\identity.json') -Raw | ConvertFrom-Json
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makepri.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $sdk) {
    throw 'The Windows SDK is missing.'
}

if ($version -notmatch '^[1-9]\d*\.\d+\.\d+$') {
    throw "The Store does not take the version $version."
}

$work = Join-Path ([IO.Path]::GetTempPath()) "dashy-store-$([guid]::NewGuid().ToString('N'))"
$app = Join-Path $work 'app'

function Invoke-Tool($Program, [string[]]$Arguments) {
    $said = & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {
        $said | Write-Output | Out-Host
        throw "$(Split-Path $Program -Leaf) failed."
    }
}

Add-Type -AssemblyName System.Drawing

# The mascot in the middle, with a little room around it.
function Save-Image($Name, $Width, $Height, $Share) {
    $picture = New-Object Drawing.Bitmap $Width, $Height
    $canvas = [Drawing.Graphics]::FromImage($picture)
    try {
        $canvas.InterpolationMode = 'HighQualityBicubic'
        $canvas.PixelOffsetMode = 'HighQuality'
        $side = [Math]::Round([Math]::Min($Width, $Height) * $Share)
        $canvas.DrawImage($mascot, [int](($Width - $side) / 2), [int](($Height - $side) / 2), [int]$side, [int]$side)
        $picture.Save((Join-Path $app "Images\$Name.png"))
    }
    finally {
        $canvas.Dispose()
        $picture.Dispose()
    }
}

try {
    New-Item -ItemType Directory -Force $Output, (Join-Path $app 'Images') | Out-Null
    & $Dotnet publish (Join-Path $root 'src\Dashy.App\Dashy.App.csproj') --configuration Release --runtime win-x64 --self-contained --output $app --nologo "-p:Version=$version"
    if ($LASTEXITCODE -ne 0) {
        throw 'The build failed.'
    }

    Get-ChildItem $app -Recurse -Filter *.pdb | Remove-Item
    $mascot = [Drawing.Image]::FromFile((Join-Path $root 'src\Dashy.App\Assets\Mascot\01\Neutral.png'))
    try {
        foreach ($scale in 100, 200) {
            $by = $scale / 100
            Save-Image "StoreLogo.scale-$scale" (50 * $by) (50 * $by) 1
            Save-Image "Square44x44Logo.scale-$scale" (44 * $by) (44 * $by) 1
            Save-Image "Square150x150Logo.scale-$scale" (150 * $by) (150 * $by) 0.7
            Save-Image "Wide310x150Logo.scale-$scale" (310 * $by) (150 * $by) 0.7
        }

        foreach ($size in 16, 24, 32, 48, 256) {
            Save-Image "Square44x44Logo.targetsize-$size" $size $size 1
            Save-Image "Square44x44Logo.targetsize-${size}_altform-unplated" $size $size 1
            Save-Image "Square44x44Logo.targetsize-${size}_altform-lightunplated" $size $size 1
        }
    }
    finally {
        $mascot.Dispose()
    }

    $manifest = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'store\AppxManifest.xml'))
    $values = @{ Name = $identity.Name; Publisher = $identity.Publisher; PublisherName = $identity.PublisherName; Version = "$version.0" }
    foreach ($key in $values.Keys) {
        $manifest = $manifest.Replace("{$key}", [Security.SecurityElement]::Escape($values[$key]))
    }

    [IO.File]::WriteAllText((Join-Path $app 'AppxManifest.xml'), $manifest)
    $config = Join-Path $work 'priconfig.xml'
    Invoke-Tool $sdk.FullName @('createconfig', '/cf', $config, '/dq', 'en-US', '/o')
    Invoke-Tool $sdk.FullName @('new', '/pr', $app, '/cf', $config, '/mn', (Join-Path $app 'AppxManifest.xml'), '/of', (Join-Path $app 'resources.pri'), '/o')
    Invoke-Tool (Join-Path $sdk.DirectoryName 'makeappx.exe') @('pack', '/d', $app, '/p', (Join-Path $Output 'Dashy-Store.msix'), '/o')
}
finally {
    if (Test-Path $work) {
        Remove-Item $work -Recurse -Force
    }
}

if ($identity.Publisher -match '0{8}-') {
    Write-Warning 'The Store does not take it yet: fill in scripts\installers\store\identity.json with the names from Partner Center.'
}

if (-not (Test-Path (Join-Path $root 'src\Dashy.App\google-client.json'))) {
    Write-Warning 'Without src\Dashy.App\google-client.json this one cannot sign in to Google.'
}
