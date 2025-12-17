# ==============================================================================
# OrderService - User Secrets Setup Script (PowerShell)
# ==============================================================================
# This script initializes .NET User Secrets for local development
# Run from: src/backend/OrderService directory
# Usage: .\setup-user-secrets.ps1
# ==============================================================================

Write-Host "================================" -ForegroundColor Cyan
Write-Host "OrderService - User Secrets Setup" -ForegroundColor Cyan
Write-Host "================================" -ForegroundColor Cyan
Write-Host ""

$projectPath = "..\OrderService.Api\OrderService.Api.csproj"

if (-not (Test-Path $projectPath)) {
    Write-Host "ERROR: Project file not found at $projectPath" -ForegroundColor Red
    Write-Host "Please run this script from the OrderService root directory" -ForegroundColor Red
    exit 1
}

Write-Host "Setting up User Secrets for local development..." -ForegroundColor Yellow
Write-Host ""

# Database Credentials
Write-Host "[1/4] Configuring Database Credentials..." -ForegroundColor Green
dotnet user-secrets set "Database:Username" "postgres" --project $projectPath
dotnet user-secrets set "Database:Password" "__YOUR_PASSWORD__" --project $projectPath

# RabbitMQ Credentials
Write-Host "[2/4] Configuring RabbitMQ Credentials..." -ForegroundColor Green
dotnet user-secrets set "RabbitMQ:Username" "leadsheet_rabbit" --project $projectPath
dotnet user-secrets set "RabbitMQ:Password" "__YOUR_PASSWORD__" --project $projectPath

# JWT Configuration (if needed for local development)
Write-Host "[3/4] Configuring JWT Secrets..." -ForegroundColor Green
dotnet user-secrets set "Jwt:SecretKey" "local-development-secret-key-min-64-chars-for-security-testing-only!" --project $projectPath

# Redis Configuration (if needed)
Write-Host "[4/4] Configuring Redis (optional)..." -ForegroundColor Green
dotnet user-secrets set "Redis:Password" "__YOUR_PASSWORD__" --project $projectPath

Write-Host ""
Write-Host "================================" -ForegroundColor Cyan
Write-Host "User Secrets Setup Complete!" -ForegroundColor Green
Write-Host "================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "To view all secrets:" -ForegroundColor Yellow
Write-Host "  dotnet user-secrets list --project $projectPath" -ForegroundColor White
Write-Host ""
Write-Host "To add/update individual secrets:" -ForegroundColor Yellow
Write-Host "  dotnet user-secrets set ""Key:Name"" ""value"" --project $projectPath" -ForegroundColor White
Write-Host ""
Write-Host "To remove a secret:" -ForegroundColor Yellow
Write-Host "  dotnet user-secrets remove ""Key:Name"" --project $projectPath" -ForegroundColor White
Write-Host ""
Write-Host "To clear all secrets:" -ForegroundColor Yellow
Write-Host "  dotnet user-secrets clear --project $projectPath" -ForegroundColor White
Write-Host ""
Write-Host "Secrets are stored in:" -ForegroundColor Yellow
Write-Host "  %APPDATA%\Microsoft\UserSecrets\orderservice-api-secrets-c8f3d9e2-4a1b-4b5c-9d3e-5f6a7b8c9d0e" -ForegroundColor White
Write-Host ""
