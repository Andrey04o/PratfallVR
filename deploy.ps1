param(
    [string]$Configuration = "Debug",
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Pratfall",
    [string]$ModName = "pratfall_vr"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

dotnet build (Join-Path $root "ExampleMod.csproj") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "build failed" }

$dll = Join-Path $root ".godot\mono\temp\bin\$Configuration\ExampleMod.dll"
$manifest = Join-Path $root "example_mod\manifest.json"
$target = Join-Path $GameDir "mods\$ModName"

if (-not (Test-Path $dll)) { throw "missing build output: $dll" }
if (-not (Test-Path $target)) { New-Item -ItemType Directory -Path $target | Out-Null }

Copy-Item $dll $target -Force
Copy-Item $manifest $target -Force

$assets = Join-Path $root "assets"
if (Test-Path $assets) {
    $assetTarget = Join-Path $target "assets"
    if (-not (Test-Path $assetTarget)) { New-Item -ItemType Directory -Path $assetTarget | Out-Null }
    Copy-Item (Join-Path $assets "*") $assetTarget -Recurse -Force
}

Write-Output "deployed to $target"
Get-ChildItem $target | Select-Object Name, Length
