<#
.SYNOPSIS
    Create Azure Container Apps Environment.

.DESCRIPTION
    Creates a Container Apps Environment which hosts all Container Apps.
    The environment provides networking, logging, and Dapr integration.
    All Container Apps in the same environment can communicate internally.

.PARAMETER EnvironmentName
    Required. Name of the Container Apps environment.
    Convention: {project}-{environment}-env (e.g., leadsheet-dev-env)

.PARAMETER ResourceGroupName
    Required. The resource group to create the environment in.

.PARAMETER Location
    Required. Azure region for the environment.

.PARAMETER LogAnalyticsWorkspaceId
    Required. Log Analytics workspace customer ID.
    Get from: az monitor log-analytics workspace show --query customerId

.PARAMETER LogAnalyticsWorkspaceKey
    Required. Log Analytics workspace primary shared key.
    Get from: az monitor log-analytics workspace get-shared-keys --query primarySharedKey

.PARAMETER InternalOnly
    Optional. Create environment without public load balancer.
    Default: $false
    Set to $true for fully internal workloads (requires VNET).

.EXAMPLE
    # Create Container Apps environment
    $workspaceId = az monitor log-analytics workspace show -n "log-leadsheet-dev" -g "rg-leadsheet-dev" --query customerId -o tsv
    $workspaceKey = az monitor log-analytics workspace get-shared-keys -n "log-leadsheet-dev" -g "rg-leadsheet-dev" --query primarySharedKey -o tsv
    .\create-container-app-env.ps1 -EnvironmentName "leadsheet-dev-env" -ResourceGroupName "rg-leadsheet-dev" -Location "japaneast" -LogAnalyticsWorkspaceId $workspaceId -LogAnalyticsWorkspaceKey $workspaceKey

.NOTES
    Idempotent - creates if not exists.
    Environment creation takes 2-5 minutes.
    All Container Apps share the environment's logging and networking.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$EnvironmentName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Location,

    [Parameter(Mandatory = $true)]
    [string]$LogAnalyticsWorkspaceId,

    [Parameter(Mandatory = $true)]
    [string]$LogAnalyticsWorkspaceKey,

    [Parameter(Mandatory = $false)]
    [switch]$InternalOnly
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container Apps Environment Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Environment:    $EnvironmentName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Location:       $Location"
Write-Host "Internal Only:  $InternalOnly"

# Check if environment exists
Write-Host "`nChecking if environment exists..." -ForegroundColor Yellow
$existingEnv = az containerapp env show `
    --name $EnvironmentName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if ($existingEnv) {
    Write-Host "Container Apps Environment already exists." -ForegroundColor Green
    Write-Host "Provisioning State: $($existingEnv.properties.provisioningState)" -ForegroundColor White
}
else {
    Write-Host "Creating Container Apps Environment..." -ForegroundColor Yellow
    Write-Host "(This may take 2-5 minutes)" -ForegroundColor Gray
    
    $createArgs = @(
        "containerapp", "env", "create"
        "--name", $EnvironmentName
        "--resource-group", $ResourceGroupName
        "--location", $Location
        "--logs-workspace-id", $LogAnalyticsWorkspaceId
        "--logs-workspace-key", $LogAnalyticsWorkspaceKey
    )
    
    if ($InternalOnly) {
        $createArgs += "--internal-only"
    }
    
    & az @createArgs
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create Container Apps Environment."
        exit 1
    }
    
    Write-Host "Container Apps Environment created successfully!" -ForegroundColor Green
}

# Get environment details
Write-Host "`nRetrieving environment details..." -ForegroundColor Yellow

$env = az containerapp env show `
    --name $EnvironmentName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

# Output environment details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:            $($env.name)" -ForegroundColor White
Write-Host "Location:        $($env.location)" -ForegroundColor White
Write-Host "State:           $($env.properties.provisioningState)" -ForegroundColor White
Write-Host "Default Domain:  $($env.properties.defaultDomain)" -ForegroundColor White
Write-Host "Static IP:       $($env.properties.staticIp)" -ForegroundColor White

if ($env.properties.vnetConfiguration) {
    Write-Host "`nVNET Configuration:" -ForegroundColor Yellow
    Write-Host "  Internal: $($env.properties.vnetConfiguration.internal)" -ForegroundColor Gray
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "CONTAINER_APPS_ENVIRONMENT=$EnvironmentName"
Write-Host "CONTAINER_APPS_DOMAIN=$($env.properties.defaultDomain)"

# Internal service URL pattern
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Internal Service URL Pattern:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "https://<app-name>.internal.$($env.properties.defaultDomain)"
Write-Host "Example: https://user-service.internal.$($env.properties.defaultDomain)"

Write-Host "`nContainer Apps Environment setup complete!" -ForegroundColor Green

return @{
    EnvironmentName = $EnvironmentName
    DefaultDomain   = $env.properties.defaultDomain
    StaticIp        = $env.properties.staticIp
    ResourceId      = $env.id
}
