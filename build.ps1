# Build, test, self-check and optionally publish (Windows PowerShell)
param(
    [switch]$Publish
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$sdkVersion = (dotnet --version).Trim()
if ($sdkVersion -notlike "10.*") {
    throw "This project targets .NET 10. Install the .NET 10 SDK and ensure 'dotnet --version' reports 10.x (current: $sdkVersion)."
}
Write-Host "Using .NET SDK $sdkVersion"

Write-Host "== Build (single node to avoid MSBuild restore issues in sandboxed environments) =="
dotnet build Tetris.sln -m:1 -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

Write-Host "== Unit tests =="
dotnet run --project tests/Tetris.Tests/Tetris.Tests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Tests failed" }

Write-Host "== Self-test =="
dotnet run --project src/Tetris.Console/Tetris.Console.csproj -c Release -- --selftest
if ($LASTEXITCODE -ne 0) { throw "Self-test failed" }

if ($Publish) {
    Write-Host "== Publish =="
    dotnet publish src/Tetris.Console/Tetris.Console.csproj -c Release -o publish
    if ($LASTEXITCODE -ne 0) { throw "Publish failed" }
    Write-Host "Published to: $PSScriptRoot\publish"
}
