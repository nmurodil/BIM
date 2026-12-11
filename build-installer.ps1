param(
    [string]$RevitVersion = "2027",
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$plugin = Join-Path $root "src\ArchHelper\ArchHelper.csproj"
$installer = Join-Path $root "installer\ArchHelper.Setup\ArchHelper.Setup.csproj"
$dist = Join-Path $root "dist"
$publish = Join-Path $root "installer\ArchHelper.Setup\bin\publish"

Write-Host "1/3 Pluginni build qilamiz..." -ForegroundColor Cyan
dotnet build $plugin -c $Configuration -p:RevitVersion=$RevitVersion

Write-Host "2/3 O'rnatuvchini yig'amiz..." -ForegroundColor Cyan
dotnet publish $installer -c Release -r win-x64 --self-contained false -o $publish

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory -Path $dist | Out-Null

$setupExe = Join-Path $publish "ArchHelperSetup.exe"
if (-not (Test-Path $setupExe)) { throw "ArchHelperSetup.exe topilmadi." }

# Bitta dastur, ikki nom: BIM.exe o'rnatadi, BIM-uninstall.exe o'chiradi.
Copy-Item $setupExe (Join-Path $dist "BIM.exe")
Copy-Item $setupExe (Join-Path $dist "BIM-uninstall.exe")

Write-Host "3/3 Tayyor:" -ForegroundColor Green
Get-ChildItem $dist | Format-Table Name, Length
