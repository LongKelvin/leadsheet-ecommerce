<#
.SYNOPSIS
    Delete an entire Azure resource group (full environment teardown).

.DESCRIPTION
    Completely removes a resource group and ALL resources within it.
    This is a destructive operation - use with extreme caution!
    Intended for development/test environment cleanup.

.PARAMETER ResourceGroupName
    Required. The resource group to delete.

.PARAMETER Confirm
    Optional. Skip confirmation prompt.
    Default: $false (will prompt for double confirmation)

.PARAMETER Async
    Optional. Don't wait for deletion to complete.
    Default: $false

.EXAMPLE
    # Delete dev environment (with confirmation)
    .\delete-resource-group.ps1 -ResourceGroupName "rg-leadsheet-dev"

.EXAMPLE
    # Delete without confirmation (CI/CD pipeline)
    .\delete-resource-group.ps1 -ResourceGroupName "rg-leadsheet-test" -Confirm:$true

.NOTES
    WARNING: This deletes ALL resources in the group!
    - All Container Apps
    - All databases
    - All storage accounts
    - All networking resources
    - ALL DATA is permanently lost
    
    This action cannot be undone!
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [switch]$Confirm,

    [Parameter(Mandatory = $false)]
    [switch]$Async
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Red
Write-Host "DANGER: Resource Group Deletion" -ForegroundColor Red
Write-Host "========================================" -ForegroundColor Red
Write-Host "Resource Group: $ResourceGroupName"

# Check if resource group exists
Write-Host "`nChecking resource group..." -ForegroundColor Yellow
$rg = az group show --name $ResourceGroupName --output json 2>$null | ConvertFrom-Json

if (-not $rg) {
    Write-Host "Resource group '$ResourceGroupName' not found. Nothing to delete." -ForegroundColor Yellow
    exit 0
}

# List all resources in the group
Write-Host "`nFetching resources in group..." -ForegroundColor Yellow
$resources = az resource list --resource-group $ResourceGroupName --output json | ConvertFrom-Json

Write-Host "`n========================================" -ForegroundColor Red
Write-Host "Resources to be PERMANENTLY deleted:" -ForegroundColor Red
Write-Host "========================================" -ForegroundColor Red
Write-Host "Resource Group: $($rg.name)" -ForegroundColor White
Write-Host "Location:       $($rg.location)" -ForegroundColor Gray
Write-Host "Resources:      $($resources.Count)" -ForegroundColor White

# Group resources by type
$resourceTypes = $resources | Group-Object { $_.type }
foreach ($type in $resourceTypes) {
    Write-Host "`n$($type.Name) ($($type.Count)):" -ForegroundColor Yellow
    foreach ($res in $type.Group) {
        Write-Host "  - $($res.name)" -ForegroundColor Gray
    }
}

# Calculate approximate cost impact
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Impact Analysis" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$containerApps = $resources | Where-Object { $_.type -like "*containerApps*" }
$databases = $resources | Where-Object { $_.type -like "*postgresql*" -or $_.type -like "*cosmosDB*" }
$storage = $resources | Where-Object { $_.type -like "*storageAccounts*" }
$redis = $resources | Where-Object { $_.type -like "*Redis*" }

if ($containerApps.Count -gt 0) {
    Write-Host "Container Apps:    $($containerApps.Count) (will stop incurring compute costs)" -ForegroundColor Gray
}
if ($databases.Count -gt 0) {
    Write-Host "Databases:         $($databases.Count) (ALL DATA WILL BE LOST)" -ForegroundColor Red
}
if ($storage.Count -gt 0) {
    Write-Host "Storage Accounts:  $($storage.Count) (ALL FILES WILL BE LOST)" -ForegroundColor Red
}
if ($redis.Count -gt 0) {
    Write-Host "Redis Caches:      $($redis.Count) (session data will be lost)" -ForegroundColor Yellow
}

# Double confirmation for safety
if (-not $Confirm) {
    Write-Host "`n" -ForegroundColor Red
    Write-Host "!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!" -ForegroundColor Red
    Write-Host "!!  THIS ACTION CANNOT BE UNDONE   !!" -ForegroundColor Red
    Write-Host "!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!" -ForegroundColor Red
    Write-Host "`n"
    
    $response1 = Read-Host "Type the resource group name to confirm deletion"
    
    if ($response1 -ne $ResourceGroupName) {
        Write-Host "Name mismatch. Deletion cancelled." -ForegroundColor Yellow
        exit 0
    }
    
    $response2 = Read-Host "Are you ABSOLUTELY sure? Type 'DELETE' to proceed"
    
    if ($response2 -ne "DELETE") {
        Write-Host "Deletion cancelled." -ForegroundColor Yellow
        exit 0
    }
}

# Delete the resource group
Write-Host "`nDeleting resource group..." -ForegroundColor Yellow
Write-Host "This may take several minutes..." -ForegroundColor Gray

if ($Async) {
    az group delete `
        --name $ResourceGroupName `
        --yes `
        --no-wait
    
    Write-Host "Deletion started asynchronously." -ForegroundColor Yellow
    Write-Host "Monitor progress in Azure Portal or with:" -ForegroundColor Gray
    Write-Host "  az group show --name $ResourceGroupName" -ForegroundColor Gray
}
else {
    az group delete `
        --name $ResourceGroupName `
        --yes

    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to delete resource group."
        exit 1
    }
}

# Output summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deletion Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Resource Group: $ResourceGroupName" -ForegroundColor Green
Write-Host "Resources:      $($resources.Count) deleted" -ForegroundColor Green

Write-Host "`nEnvironment has been completely removed." -ForegroundColor Green
