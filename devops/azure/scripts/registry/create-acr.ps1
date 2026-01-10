<#
.SYNOPSIS
    Create Azure Container Registry (ACR).

.DESCRIPTION
    Creates an Azure Container Registry for storing Docker images.
    Configures admin access and optionally sets up managed identity.
    ACR is required before deploying any container workloads.

.PARAMETER RegistryName
    Required. Name of the container registry (globally unique).
    Convention: acr{project}{environment}{suffix} (e.g., acrleadsheetdevjd)
    Must be lowercase alphanumeric, 5-50 characters.

.PARAMETER ResourceGroupName
    Required. The resource group to create the registry in.

.PARAMETER Location
    Required. Azure region for the registry.
    Should match your deployment region for faster pulls.

.PARAMETER Sku
    Optional. Pricing tier.
    Default: Basic (cheapest, suitable for dev)
    Options: Basic, Standard, Premium
    - Basic: 10GB storage, limited throughput
    - Standard: 100GB storage, better throughput
    - Premium: 500GB, geo-replication, private endpoints

.PARAMETER EnableAdminUser
    Optional. Enable admin user for password-based auth.
    Default: $true (required for Container Apps without managed identity)
    Set to $false when using only managed identity.

.EXAMPLE
    # Create Basic tier registry
    .\create-acr.ps1 -RegistryName "acrleadsheetdev" -ResourceGroupName "rg-leadsheet-dev" -Location "japaneast"

.EXAMPLE
    # Create Standard tier for production
    .\create-acr.ps1 -RegistryName "acrleadsheetprod" -ResourceGroupName "rg-leadsheet-prod" -Location "japaneast" -Sku "Standard"

.NOTES
    Idempotent - creates if not exists.
    Registry name must be globally unique across all Azure subscriptions.
    After creation, use acr-login.ps1 to authenticate Docker.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[a-z0-9]{5,50}$')]
    [string]$RegistryName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Location,

    [Parameter(Mandatory = $false)]
    [ValidateSet("Basic", "Standard", "Premium")]
    [string]$Sku = "Basic",

    [Parameter(Mandatory = $false)]
    [bool]$EnableAdminUser = $true
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure Container Registry Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Registry:       $RegistryName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Location:       $Location"
Write-Host "SKU:            $Sku"
Write-Host "Admin User:     $EnableAdminUser"

# Check if ACR name is available
Write-Host "`nChecking registry name availability..." -ForegroundColor Yellow
$nameCheck = az acr check-name --name $RegistryName --output json | ConvertFrom-Json

if (-not $nameCheck.nameAvailable -and $nameCheck.reason -eq "AlreadyExists") {
    # Check if it's ours
    $existingAcr = az acr show --name $RegistryName --output json 2>$null | ConvertFrom-Json
    
    if ($existingAcr -and $existingAcr.resourceGroup -eq $ResourceGroupName) {
        Write-Host "Container Registry already exists in this resource group." -ForegroundColor Green
    }
    else {
        Write-Error "Registry name '$RegistryName' is already taken by another subscription."
        exit 1
    }
}
elseif (-not $nameCheck.nameAvailable) {
    Write-Error "Registry name '$RegistryName' is not available: $($nameCheck.message)"
    exit 1
}
else {
    # Create the registry
    Write-Host "Creating Container Registry..." -ForegroundColor Yellow
    
    az acr create `
        --name $RegistryName `
        --resource-group $ResourceGroupName `
        --location $Location `
        --sku $Sku `
        --admin-enabled $EnableAdminUser `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create Container Registry."
        exit 1
    }
    
    Write-Host "Container Registry created successfully!" -ForegroundColor Green
}

# Get registry details
Write-Host "`nRetrieving registry details..." -ForegroundColor Yellow

$acr = az acr show --name $RegistryName --output json | ConvertFrom-Json

# Get login server
$loginServer = $acr.loginServer

# Get credentials if admin user is enabled
$username = $null
$password = $null

if ($EnableAdminUser) {
    $credentials = az acr credential show --name $RegistryName --output json | ConvertFrom-Json
    $username = $credentials.username
    $password = $credentials.passwords[0].value
}

# Output registry details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Container Registry Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:         $($acr.name)" -ForegroundColor White
Write-Host "Login Server: $loginServer" -ForegroundColor White
Write-Host "Location:     $($acr.location)" -ForegroundColor White
Write-Host "SKU:          $($acr.sku.name)" -ForegroundColor White
Write-Host "Admin:        $($acr.adminUserEnabled)" -ForegroundColor White
Write-Host "State:        $($acr.provisioningState)" -ForegroundColor White

if ($username) {
    Write-Host "`nAdmin Credentials:" -ForegroundColor Yellow
    Write-Host "Username: $username" -ForegroundColor White
    Write-Host "Password: ******* (use -Verbose to see)" -ForegroundColor White
    Write-Verbose "Password: $password"
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ACR_NAME=$RegistryName"
Write-Host "ACR_LOGIN_SERVER=$loginServer"
if ($username) {
    Write-Host "ACR_USERNAME=$username"
    Write-Host "# ACR_PASSWORD stored securely - retrieve via:"
    Write-Host "# az acr credential show --name $RegistryName --query 'passwords[0].value' -o tsv"
}

# Docker login command
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Docker Login Command:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "az acr login --name $RegistryName"
Write-Host "# OR with password:"
Write-Host "# docker login $loginServer -u $username -p <password>"

Write-Host "`nContainer Registry setup complete!" -ForegroundColor Green

# Return object for script chaining
return @{
    RegistryName = $RegistryName
    LoginServer  = $loginServer
    ResourceId   = $acr.id
    Username     = $username
}
