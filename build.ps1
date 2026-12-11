param(
    [string]$RevitVersion = "2027",
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "src\ArchHelper\ArchHelper.csproj"

Write-Host "Build: Revit $RevitVersion ($Configuration)" -ForegroundColor Cyan
dotnet build $project -c $Configuration -p:RevitVersion=$RevitVersion

Write-Host ""
Write-Host "Tayyor. DLL joyi:" -ForegroundColor Green
Write-Host (Join-Path $PSScriptRoot "src\ArchHelper\bin\$Configuration\ArchHelper.dll")
