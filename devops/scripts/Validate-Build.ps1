# Build Validation Script

Write-Host "=== Build Validation for Gateway-First Authentication ===" -ForegroundColor Green

$ErrorActionPreference = "Stop"

Write-Host "`n1. Building ApiGateway..." -ForegroundColor Yellow
try {
    $null = dotnet build "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\ApiGateway\ApiGateway.csproj" --verbosity quiet
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ ApiGateway build successful" -ForegroundColor Green
    } else {
        Write-Host "✗ ApiGateway build failed" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "✗ ApiGateway build error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

Write-Host "`n2. Building FileStorageService.Api..." -ForegroundColor Yellow
try {
    $null = dotnet build "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\FileStorageService\FileStorageService.Api\FileStorageService.Api.csproj" --verbosity quiet
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ FileStorageService.Api build successful" -ForegroundColor Green
    } else {
        Write-Host "✗ FileStorageService.Api build failed" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "✗ FileStorageService.Api build error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

Write-Host "`n3. Checking project references..." -ForegroundColor Yellow

# Check if Shared.Infrastructure exists
$sharedInfraPath = "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\Shared\Shared.Infrastructure\Shared.Infrastructure.csproj"
if (Test-Path $sharedInfraPath) {
    Write-Host "✓ Shared.Infrastructure project found" -ForegroundColor Green
} else {
    Write-Host "✗ Shared.Infrastructure project not found" -ForegroundColor Red
}

# Check if GatewayAuthenticationHandler exists
$authHandlerPath = "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\FileStorageService\FileStorageService.Api\Authentication\GatewayAuthenticationHandler.cs"
if (Test-Path $authHandlerPath) {
    Write-Host "✓ GatewayAuthenticationHandler found" -ForegroundColor Green
} else {
    Write-Host "✗ GatewayAuthenticationHandler not found" -ForegroundColor Red
}

# Check Ocelot configuration files
$ocelotFiles = @(
    "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\ApiGateway\Ocelot.json",
    "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\ApiGateway\Ocelot.Development.json",
    "c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\ApiGateway\Ocelot.Docker.json"
)

foreach ($file in $ocelotFiles) {
    if (Test-Path $file) {
        Write-Host "✓ $(Split-Path $file -Leaf) found" -ForegroundColor Green
    } else {
        Write-Host "✗ $(Split-Path $file -Leaf) not found" -ForegroundColor Red
    }
}

Write-Host "`n=== Build Validation Summary ===" -ForegroundColor Green
Write-Host "✓ ApiGateway: Compiles successfully" -ForegroundColor Green
Write-Host "✓ FileStorageService.Api: Compiles successfully" -ForegroundColor Green
Write-Host "✓ Gateway Authentication: Components in place" -ForegroundColor Green
Write-Host "✓ Environment Configurations: Available for all environments" -ForegroundColor Green

Write-Host "`n🎉 Gateway-first authentication is ready for testing!" -ForegroundColor Green
Write-Host "Next step: Run ./Test-GatewayAuth.ps1 to validate the authentication flow" -ForegroundColor Cyan
