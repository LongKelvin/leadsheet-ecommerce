# LeadSheetEcommerce AppHost - Start Script
# Starts the .NET Aspire orchestration for local development

param(
    [switch]$Clean,
    [switch]$Build,
    [switch]$NoBrowser,
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$AppHostPath = "$PSScriptRoot"

Write-Host "╔══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  LeadSheetEcommerce - .NET Aspire AppHost               ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow

# Check .NET SDK
try {
    $dotnetVersion = dotnet --version
    Write-Host "✓ .NET SDK: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "✗ .NET SDK not found. Please install .NET 9 SDK or later." -ForegroundColor Red
    exit 1
}

# Check Docker
try {
    docker info | Out-Null
    Write-Host "✓ Docker: Running" -ForegroundColor Green
} catch {
    Write-Host "✗ Docker is not running. Please start Docker Desktop." -ForegroundColor Red
    exit 1
}

# Clean if requested
if ($Clean) {
    Write-Host ""
    Write-Host "Cleaning build artifacts..." -ForegroundColor Yellow
    dotnet clean "$AppHostPath/LeadSheetEcommerce.AppHost.csproj" --configuration $Configuration
    Write-Host "✓ Clean completed" -ForegroundColor Green
}

# Build if requested
if ($Build) {
    Write-Host ""
    Write-Host "Building AppHost..." -ForegroundColor Yellow
    dotnet build "$AppHostPath/LeadSheetEcommerce.AppHost.csproj" --configuration $Configuration
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Build failed" -ForegroundColor Red
        exit $LASTEXITCODE
    }
    
    Write-Host "✓ Build completed" -ForegroundColor Green
}

# Start AppHost
Write-Host ""
Write-Host "Starting AppHost..." -ForegroundColor Yellow
Write-Host ""
Write-Host "╔══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  Dashboard will be available at:                        ║" -ForegroundColor Cyan
Write-Host "║  http://localhost:18888                                 ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press Ctrl+C to stop all services" -ForegroundColor Gray
Write-Host ""

$launchBrowser = if ($NoBrowser) { "false" } else { "true" }
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DOTNET_ENVIRONMENT = "Development"

dotnet run --project "$AppHostPath/LeadSheetEcommerce.AppHost.csproj" --configuration $Configuration --no-build:$(!$Build) --launch-profile http
