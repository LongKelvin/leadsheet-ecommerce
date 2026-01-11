<#
.SYNOPSIS
    Manually scale a Container App's replicas.

.DESCRIPTION
    Override the auto-scaling settings to set specific min/max replica counts.
    Useful for performance testing, cost control, or high-traffic events.

.PARAMETER AppName
    Required. Name of the Container App to scale.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER MinReplicas
    Required. Minimum number of replicas.
    Set to 0 to allow scale-to-zero.

.PARAMETER MaxReplicas
    Required. Maximum number of replicas.
    Container Apps supports up to 30 replicas per revision.

.EXAMPLE
    # Scale to always have at least 2 replicas
    .\scale-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -MinReplicas 2 -MaxReplicas 5

.EXAMPLE
    # Scale to zero for cost savings (dev environment)
    .\scale-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -MinReplicas 0 -MaxReplicas 1

.EXAMPLE
    # Prepare for high traffic
    .\scale-container.ps1 -AppName "api-gateway" -ResourceGroupName "rg-leadsheet-prod" -MinReplicas 5 -MaxReplicas 30

.NOTES
    Scale-to-zero may cause cold start delays.
    For production workloads, consider MinReplicas >= 1.
    Scaling rules may override these settings if HTTP or custom scaling is configured.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [ValidateRange(0, 30)]
    [int]$MinReplicas,

    [Parameter(Mandatory = $true)]
    [ValidateRange(1, 30)]
    [int]$MaxReplicas
)

$ErrorActionPreference = "Stop"

# Validate min <= max
if ($MinReplicas -gt $MaxReplicas) {
    Write-Error "MinReplicas ($MinReplicas) cannot be greater than MaxReplicas ($MaxReplicas)."
    exit 1
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Scaling" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Min Replicas:   $MinReplicas"
Write-Host "Max Replicas:   $MaxReplicas"

# Get current app details
Write-Host "`nFetching current scale configuration..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found."
    exit 1
}

$currentMin = $app.properties.template.scale.minReplicas
$currentMax = $app.properties.template.scale.maxReplicas

Write-Host "Current Scale:  $currentMin - $currentMax replicas" -ForegroundColor Gray

# Update scale settings
Write-Host "`nUpdating scale configuration..." -ForegroundColor Yellow

az containerapp update `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --min-replicas $MinReplicas `
    --max-replicas $MaxReplicas `
    --output none

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to update scale configuration."
    exit 1
}

# Verify update
$updatedApp = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

$newMin = $updatedApp.properties.template.scale.minReplicas
$newMax = $updatedApp.properties.template.scale.maxReplicas

# Output summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Scale Update Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName" -ForegroundColor White
Write-Host "Previous Scale: $currentMin - $currentMax replicas" -ForegroundColor Gray
Write-Host "New Scale:      $newMin - $newMax replicas" -ForegroundColor Green

# Show cost implications
if ($newMin -eq 0) {
    Write-Host "`nNote: Scale-to-zero is enabled." -ForegroundColor Yellow
    Write-Host "- Cost savings during idle periods" -ForegroundColor Gray
    Write-Host "- May experience cold start delays (10-30 seconds)" -ForegroundColor Gray
}
elseif ($newMin -ge 2) {
    Write-Host "`nNote: Always-on replicas configured." -ForegroundColor Yellow
    Write-Host "- Higher availability" -ForegroundColor Gray
    Write-Host "- Higher cost (~\$0.10/hour per replica for Consumption plan)" -ForegroundColor Gray
}

Write-Host "`nScaling complete!" -ForegroundColor Green
