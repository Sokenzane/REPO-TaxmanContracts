# Builds Taxman Contracts and creates the Thunderstore package in dist\.
param([string]$Configuration = "Release")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content (Join-Path $root "manifest.json") -Raw | ConvertFrom-Json
$version = $manifest.version_number

dotnet build (Join-Path $root "TaxmanContracts.csproj") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$stage = Join-Path $root "dist\stage"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path (Join-Path $stage "BepInEx\plugins\TaxmanContracts") | Out-Null
Copy-Item (Join-Path $root "manifest.json"), (Join-Path $root "README.md"), (Join-Path $root "CHANGELOG.md"), (Join-Path $root "icon.png") $stage
Copy-Item (Join-Path $root "bin\$Configuration\TaxmanContracts.dll") (Join-Path $stage "BepInEx\plugins\TaxmanContracts")

$zip = Join-Path $root "dist\TaxmanContracts-$version.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Remove-Item $stage -Recurse -Force
Write-Host "Package written to $zip"
