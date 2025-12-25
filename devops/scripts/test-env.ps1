# Test script to verify environment configuration
# Usage: 
#   Local development: .\test-env.ps1
#   Docker environment: docker run -v ${PWD}:/app -w /app mcr.microsoft.com/dotnet/sdk:9.0 pwsh ./test-env.ps1

Write-Host "=== Environment Detection Test ===" -ForegroundColor Cyan

# Check current directory and available .env files
Write-Host "`nCurrent Directory: $(Get-Location)" -ForegroundColor Yellow
Write-Host "Available .env files:" -ForegroundColor Yellow
Get-ChildItem -Path "devops" -Name "*.env*" | ForEach-Object { Write-Host "  $_" -ForegroundColor Green }

# Check environment variables
Write-Host "`nEnvironment Variables:" -ForegroundColor Yellow
Write-Host "  DOTNET_RUNNING_IN_CONTAINER: $($env:DOTNET_RUNNING_IN_CONTAINER)" -ForegroundColor White
Write-Host "  ASPNETCORE_ENVIRONMENT: $($env:ASPNETCORE_ENVIRONMENT)" -ForegroundColor White

# Simulate environment detection logic
$isDockerEnvironment = $env:DOTNET_RUNNING_IN_CONTAINER -eq "true" -or $env:ASPNETCORE_ENVIRONMENT -eq "Docker"

Write-Host "`nDetected Environment:" -ForegroundColor Yellow
if ($isDockerEnvironment) {
    Write-Host "  Docker/Container Environment" -ForegroundColor Green
    Write-Host "  Will use: .env.docker" -ForegroundColor Green
    Write-Host "  UserService URL: http://userservice:80" -ForegroundColor Green
    Write-Host "  Database Host: leadsheet-db" -ForegroundColor Green
} else {
    Write-Host "  Local Development Environment" -ForegroundColor Green
    Write-Host "  Will use: .env.local" -ForegroundColor Green
    Write-Host "  UserService URL: http://localhost:5000" -ForegroundColor Green
    Write-Host "  Database Host: localhost" -ForegroundColor Green
}

# Check if expected .env file exists
$expectedEnvFile = if ($isDockerEnvironment) { ".env.docker" } else { ".env.local" }
$envPath = Join-Path "devops" $expectedEnvFile
if (Test-Path $envPath) {
    Write-Host "`n✓ Expected env file ($expectedEnvFile) exists in devops folder" -ForegroundColor Green
} else {
    Write-Host "`n✗ Expected env file ($expectedEnvFile) NOT found in devops folder" -ForegroundColor Red
}

Write-Host "`n=== Test Complete ===" -ForegroundColor Cyan
