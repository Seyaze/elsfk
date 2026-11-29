# 一键构建、测试、自检与发布（Windows PowerShell）
param(
    [switch]$Publish
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "== 构建（单节点，避免受限环境下的 MSBuild 并行还原问题） =="
dotnet build Tetris.sln -m:1 -c Release
if ($LASTEXITCODE -ne 0) { throw "构建失败" }

Write-Host "== 单元测试 =="
dotnet run --project tests/Tetris.Tests/Tetris.Tests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "测试失败" }

Write-Host "== 自检 =="
dotnet run --project src/Tetris.Console/Tetris.Console.csproj -c Release -- --selftest
if ($LASTEXITCODE -ne 0) { throw "自检失败" }

if ($Publish) {
    Write-Host "== 发布 =="
    dotnet publish src/Tetris.Console/Tetris.Console.csproj -c Release -o publish
    if ($LASTEXITCODE -ne 0) { throw "发布失败" }
    Write-Host "发布产物：$PSScriptRoot\publish"
}
