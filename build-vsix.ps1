# Build script for SQL Hunting Dog VSIX Extension
# Run this in PowerShell on Windows

$ErrorActionPreference = "Stop"

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptPath

Write-Host "=== Building SQL Hunting Dog VSIX Extension ===" -ForegroundColor Cyan
Write-Host ""

# Find MSBuild
$msbuildPath = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if (-not (Test-Path $msbuildPath)) {
    $msbuildPath = "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
}
if (-not (Test-Path $msbuildPath)) {
    $msbuildPath = "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
}
if (-not (Test-Path $msbuildPath)) {
    Write-Host "ERROR: MSBuild.exe not found. Please install Visual Studio 2022." -ForegroundColor Red
    exit 1
}

Write-Host "Using MSBuild: $msbuildPath" -ForegroundColor Green
Write-Host ""

# Step 1: Build base HuntingDog project (.NET 3.5 - for shared code)
Write-Host "Step 1/3: Building HuntingDog base project..." -ForegroundColor Yellow
& $msbuildPath "HuntingDog\HuntingDog.csproj" /p:Configuration=Debug /v:minimal /nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to build HuntingDog project" -ForegroundColor Red
    exit 1
}
Write-Host "✓ HuntingDog project built successfully" -ForegroundColor Green
Write-Host ""

# Step 2: Restore NuGet packages for VSIX
Write-Host "Step 2/3: Restoring NuGet packages for VSIX..." -ForegroundColor Yellow
& $msbuildPath "HuntingDog.VSIX\HuntingDog.VSIX.csproj" /t:Restore /p:Configuration=Debug /v:minimal /nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to restore NuGet packages" -ForegroundColor Red
    exit 1
}
Write-Host "✓ NuGet packages restored" -ForegroundColor Green
Write-Host ""

# Step 3: Build VSIX project
Write-Host "Step 3/3: Building VSIX extension..." -ForegroundColor Yellow
& $msbuildPath "HuntingDog.VSIX\HuntingDog.VSIX.csproj" /p:Configuration=Debug /v:minimal /nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to build VSIX project" -ForegroundColor Red
    exit 1
}
Write-Host "✓ VSIX extension built successfully" -ForegroundColor Green
Write-Host ""

# Check output
$vsixPath = "HuntingDog.VSIX\bin\Debug\HuntingDog.VSIX.vsix"
if (Test-Path $vsixPath) {
    $vsixSize = (Get-Item $vsixPath).Length / 1KB
    Write-Host "=== Build Complete ===" -ForegroundColor Cyan
    Write-Host "VSIX package: $vsixPath ($([math]::Round($vsixSize, 2)) KB)" -ForegroundColor Green
    Write-Host ""
    Write-Host "Installation (SSMS 18-20):" -ForegroundColor Yellow
    Write-Host "  Manual copy required to:" -ForegroundColor White
    Write-Host "  C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Extensions\HuntingDog\" -ForegroundColor White
} else {
    Write-Host "WARNING: VSIX file not found at expected location" -ForegroundColor Yellow
}
