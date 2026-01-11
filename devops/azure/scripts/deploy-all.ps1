<#
.SYNOPSIS
    Master deployment script for LeadSheet E-Commerce Azure infrastructure.

.DESCRIPTION
    Orchestrates the complete deployment of all Azure resources and services.
    Uses individual scripts for each step, ensuring idempotent execution.
    Can be run in full or for specific services.

.PARAMETER Environment
    Required. Target environment name.
    Examples: dev, test, staging, prod

.PARAMETER Location
    Optional. Azure region for resources.
    Default: japaneast

.PARAMETER Services
    Optional. Comma-separated list of services to deploy.
    Default: all
    Options: user-service, lead-service, order-service, payment-service, 
             file-storage-service, file-delivery-service, notification-service,
             api-gateway, sheet-image-service

.PARAMETER SkipInfrastructure
    Optional. Skip infrastructure creation (resource group, ACR, etc.)
    Default: $false

.PARAMETER SkipBuild
    Optional. Skip Docker build and push.
    Default: $false

.PARAMETER DryRun
    Optional. Show what would be done without executing.
    Default: $false

.EXAMPLE
    # Full deployment to dev environment
    .\deploy-all.ps1 -Environment "dev"

.EXAMPLE
    # Deploy only user-service to dev
    .\deploy-all.ps1 -Environment "dev" -Services "user-service"

.EXAMPLE
    # Production deployment (skip infrastructure)
    .\deploy-all.ps1 -Environment "prod" -SkipInfrastructure

.EXAMPLE
    # Dry run to see what would happen
    .\deploy-all.ps1 -Environment "dev" -DryRun

.NOTES
    Prerequisites:
    - Azure CLI installed and logged in
    - Docker Desktop running
    - Access to Azure subscription
    
    This script calls other scripts in the devops/azure/scripts directory.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("dev", "test", "staging", "prod")]
    [string]$Environment,

    [Parameter(Mandatory = $false)]
    [string]$Location = "japaneast",

    [Parameter(Mandatory = $false)]
    [string]$Services = "all",

    [Parameter(Mandatory = $false)]
    [switch]$SkipInfrastructure,

    [Parameter(Mandatory = $false)]
    [switch]$SkipBuild,

    [Parameter(Mandatory = $false)]
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$ScriptRoot = $PSScriptRoot

# Configuration
$config = @{
    ResourceGroup = "rg-leadsheet-$Environment"
    AcrName = "acrleadsheet${Environment}jd"
    ContainerAppEnv = "leadsheet-$Environment-env"
    LogAnalytics = "log-leadsheet-$Environment"
    KeyVault = "kv-leadsheet-$Environment"
    Redis = "redis-leadsheet-$Environment"
    Location = $Location
}

# Service definitions with dependencies and ports
$serviceDefinitions = @{
    "user-service" = @{
        Path = "src/backend/UserService/UserService.Api"
        Port = 5001
        Dependencies = @()
        External = $true
        HealthPath = "/health"
    }
    "lead-service" = @{
        Path = "src/backend/LeadService/LeadService.Api"
        Port = 5002
        Dependencies = @("user-service")
        External = $true
        HealthPath = "/health"
    }
    "order-service" = @{
        Path = "src/backend/OrderService/OrderService.Api"
        Port = 5003
        Dependencies = @("user-service", "lead-service")
        External = $true
        HealthPath = "/health"
    }
    "payment-service" = @{
        Path = "src/backend/PaymentService/PaymentService.Api"
        Port = 5004
        Dependencies = @("user-service", "order-service")
        External = $true
        HealthPath = "/health"
    }
    "file-storage-service" = @{
        Path = "src/backend/FileStorageService/FileStorageService.Api"
        Port = 5005
        Dependencies = @("user-service")
        External = $true
        HealthPath = "/health"
    }
    "file-delivery-service" = @{
        Path = "src/backend/FileDeliveryService/FileDeliveryService.Api"
        Port = 5006
        Dependencies = @("user-service", "file-storage-service")
        External = $true
        HealthPath = "/health"
    }
    "notification-service" = @{
        Path = "src/backend/NotificationService/NotificationService.Api"
        Port = 5007
        Dependencies = @("user-service")
        External = $false
        HealthPath = "/health"
    }
    "api-gateway" = @{
        Path = "src/backend/ApiGateway"
        Port = 5000
        Dependencies = @("user-service")
        External = $true
        HealthPath = "/health"
    }
    "sheet-image-service" = @{
        Path = "src/backend/SheetImageService/SheetImageService.Api"
        Port = 5008
        Dependencies = @("file-storage-service")
        External = $true
        HealthPath = "/health"
    }
}

# Determine which services to deploy
$servicesToDeploy = if ($Services -eq "all") {
    $serviceDefinitions.Keys
}
else {
    $Services -split ","
}

# Banner
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "LeadSheet E-Commerce Azure Deployment" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Environment:      $Environment" -ForegroundColor White
Write-Host "Location:         $Location" -ForegroundColor White
Write-Host "Resource Group:   $($config.ResourceGroup)" -ForegroundColor White
Write-Host "Services:         $($servicesToDeploy -join ', ')" -ForegroundColor White
Write-Host ""

if ($DryRun) {
    Write-Host "DRY RUN MODE - No changes will be made" -ForegroundColor Yellow
    Write-Host ""
}

# Validation
Write-Host "Validating prerequisites..." -ForegroundColor Yellow

# Check Azure CLI
$azVersion = az version --output json 2>$null | ConvertFrom-Json
if (-not $azVersion) {
    Write-Error "Azure CLI not found. Please install it first."
    exit 1
}
Write-Host "  Azure CLI: OK ($($azVersion.'azure-cli'))" -ForegroundColor Green

# Check Docker
$dockerVersion = docker version --format '{{.Server.Version}}' 2>$null
if (-not $dockerVersion) {
    Write-Error "Docker not running. Please start Docker Desktop."
    exit 1
}
Write-Host "  Docker:    OK ($dockerVersion)" -ForegroundColor Green

# Check Azure login
$account = az account show --output json 2>$null | ConvertFrom-Json
if (-not $account) {
    Write-Error "Not logged in to Azure. Run: az login"
    exit 1
}
Write-Host "  Azure:     Logged in as $($account.user.name)" -ForegroundColor Green
Write-Host ""

if ($DryRun) {
    Write-Host "Would perform the following steps:" -ForegroundColor Yellow
    Write-Host "1. Create resource group: $($config.ResourceGroup)" -ForegroundColor Gray
    Write-Host "2. Create Log Analytics workspace: $($config.LogAnalytics)" -ForegroundColor Gray
    Write-Host "3. Create Container Registry: $($config.AcrName)" -ForegroundColor Gray
    Write-Host "4. Create Container Apps environment: $($config.ContainerAppEnv)" -ForegroundColor Gray
    Write-Host "5. Create Key Vault: $($config.KeyVault)" -ForegroundColor Gray
    Write-Host "6. Build and push Docker images for: $($servicesToDeploy -join ', ')" -ForegroundColor Gray
    Write-Host "7. Deploy containers for: $($servicesToDeploy -join ', ')" -ForegroundColor Gray
    exit 0
}

# Step 1: Infrastructure
if (-not $SkipInfrastructure) {
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "Step 1: Infrastructure Setup" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan

    # Resource Group
    Write-Host "`nCreating resource group..." -ForegroundColor Yellow
    & "$ScriptRoot/foundation/create-resource-group.ps1" `
        -ResourceGroupName $config.ResourceGroup `
        -Location $Location `
        -Environment $Environment

    # Log Analytics
    Write-Host "`nCreating Log Analytics workspace..." -ForegroundColor Yellow
    & "$ScriptRoot/foundation/create-log-analytics.ps1" `
        -WorkspaceName $config.LogAnalytics `
        -ResourceGroupName $config.ResourceGroup `
        -Location $Location

    # Container Registry
    Write-Host "`nCreating Container Registry..." -ForegroundColor Yellow
    & "$ScriptRoot/registry/create-acr.ps1" `
        -AcrName $config.AcrName `
        -ResourceGroupName $config.ResourceGroup `
        -Location $Location

    # Container Apps Environment
    Write-Host "`nCreating Container Apps environment..." -ForegroundColor Yellow
    & "$ScriptRoot/deploy/create-container-app-env.ps1" `
        -EnvironmentName $config.ContainerAppEnv `
        -ResourceGroupName $config.ResourceGroup `
        -Location $Location `
        -LogAnalyticsWorkspace $config.LogAnalytics

    # Key Vault
    Write-Host "`nCreating Key Vault..." -ForegroundColor Yellow
    & "$ScriptRoot/config/create-keyvault.ps1" `
        -KeyVaultName $config.KeyVault `
        -ResourceGroupName $config.ResourceGroup `
        -Location $Location
}
else {
    Write-Host "Skipping infrastructure setup (--SkipInfrastructure)" -ForegroundColor Yellow
}

# Step 2: ACR Login
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Step 2: Container Registry Login" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

& "$ScriptRoot/registry/acr-login.ps1" `
    -AcrName $config.AcrName

# Step 3: Build and Push Images
if (-not $SkipBuild) {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Step 3: Build and Push Docker Images" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan

    foreach ($serviceName in $servicesToDeploy) {
        $service = $serviceDefinitions[$serviceName]
        if (-not $service) {
            Write-Warning "Unknown service: $serviceName"
            continue
        }

        Write-Host "`nBuilding $serviceName..." -ForegroundColor Yellow
        & "$ScriptRoot/build/build-and-push-image.ps1" `
            -ImageName $serviceName `
            -AcrName $config.AcrName `
            -DockerfilePath "$($service.Path)/Dockerfile" `
            -ContextPath "src/backend"
    }
}
else {
    Write-Host "Skipping build (--SkipBuild)" -ForegroundColor Yellow
}

# Step 4: Deploy Containers
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Step 4: Deploy Containers" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# Sort services by dependencies
$deployOrder = @()
$remaining = $servicesToDeploy.Clone()

while ($remaining.Count -gt 0) {
    $ready = $remaining | Where-Object {
        $deps = $serviceDefinitions[$_].Dependencies
        ($deps.Count -eq 0) -or ($deps | Where-Object { $deployOrder -notcontains $_ }).Count -eq 0
    }
    
    if (-not $ready) {
        Write-Warning "Circular dependency detected. Deploying remaining: $($remaining -join ', ')"
        $deployOrder += $remaining
        break
    }
    
    $deployOrder += $ready
    $remaining = $remaining | Where-Object { $deployOrder -notcontains $_ }
}

Write-Host "Deployment order: $($deployOrder -join ' -> ')" -ForegroundColor Gray

foreach ($serviceName in $deployOrder) {
    $service = $serviceDefinitions[$serviceName]
    if (-not $service) { continue }

    Write-Host "`nDeploying $serviceName..." -ForegroundColor Yellow
    
    $imageTag = "latest"
    $image = "$($config.AcrName).azurecr.io/${serviceName}:${imageTag}"
    
    & "$ScriptRoot/deploy/deploy-container.ps1" `
        -AppName $serviceName `
        -ResourceGroupName $config.ResourceGroup `
        -EnvironmentName $config.ContainerAppEnv `
        -Image $image `
        -TargetPort $service.Port `
        -IsExternal:$service.External
}

# Step 5: Health Checks
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Step 5: Health Checks" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$healthResults = @()
foreach ($serviceName in $deployOrder) {
    $service = $serviceDefinitions[$serviceName]
    if (-not $service -or -not $service.External) { continue }

    Write-Host "`nChecking $serviceName..." -ForegroundColor Yellow
    try {
        $result = & "$ScriptRoot/monitoring/health-check.ps1" `
            -AppName $serviceName `
            -ResourceGroupName $config.ResourceGroup `
            -HealthPath $service.HealthPath `
            -RetryCount 3
        
        $healthResults += @{ Service = $serviceName; Healthy = $result.Healthy }
    }
    catch {
        $healthResults += @{ Service = $serviceName; Healthy = $false }
    }
}

# Summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deployment Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

Write-Host "`nEnvironment: $Environment" -ForegroundColor White
Write-Host "Resource Group: $($config.ResourceGroup)" -ForegroundColor White
Write-Host ""

Write-Host "Service Status:" -ForegroundColor Yellow
foreach ($result in $healthResults) {
    $status = if ($result.Healthy) { "Healthy" } else { "Unhealthy" }
    $color = if ($result.Healthy) { "Green" } else { "Red" }
    Write-Host "  $($result.Service.PadRight(25)) $status" -ForegroundColor $color
}

# Output useful URLs
Write-Host "`nService URLs:" -ForegroundColor Yellow
foreach ($serviceName in $deployOrder) {
    $service = $serviceDefinitions[$serviceName]
    if (-not $service -or -not $service.External) { continue }
    
    $app = az containerapp show `
        --name $serviceName `
        --resource-group $config.ResourceGroup `
        --output json 2>$null | ConvertFrom-Json
    
    if ($app -and $app.properties.configuration.ingress.fqdn) {
        Write-Host "  $($serviceName.PadRight(25)) https://$($app.properties.configuration.ingress.fqdn)" -ForegroundColor Gray
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deployment Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
