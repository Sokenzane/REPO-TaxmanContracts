# Builds Taxman Contracts and installs it into an r2modman profile.
param(
    [string]$Profile = "Taxman Dev",
    [string]$Configuration = "Release"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$profileDir = Join-Path $env:APPDATA "r2modmanPlus-local\REPO\profiles\$Profile"
if (-not (Test-Path $profileDir)) { throw "r2modman profile not found: $profileDir" }

dotnet build (Join-Path $root "TaxmanContracts.csproj") -c $Configuration "-p:BepInExCoreDir=$profileDir\BepInEx\core"
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$target = Join-Path $profileDir "BepInEx\plugins\Sokenzane-TaxmanContracts"
New-Item -ItemType Directory -Force -Path $target | Out-Null
Copy-Item (Join-Path $root "bin\$Configuration\TaxmanContracts.dll") $target -Force
Copy-Item (Join-Path $root "README.md"), (Join-Path $root "CHANGELOG.md"), (Join-Path $root "manifest.json"), (Join-Path $root "icon.png") $target -Force
Write-Host "Installed into profile '$Profile' ($target)."
