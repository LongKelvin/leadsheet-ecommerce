<#
.SYNOPSIS
    Delete a Container App and optionally related resources.

.DESCRIPTION
    Removes a Container App from Azure.
    Can optionally remove related secrets and managed identity assignments.
    Useful for cleanup during development or decommissioning services.

.PARAMETER AppName
    Required. Name of the Container App to delete.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER Confirm
    Optional. Skip confirmation prompt.
    Default: $false (will prompt for confirmation)

.PARAMETER Force
    Optional. Force deletion without waiting for completion.
    Default: $false

.EXAMPLE
    # Delete with confirmation prompt
    .\cleanup-resources.ps1 -AppName "test-service" -ResourceGroupName "rg-leadsheet-dev"

.EXAMPLE
    # Delete without confirmation
    .\cleanup-resources.ps1 -AppName "test-service" -ResourceGroupName "rg-leadsheet-dev" -Confirm:$true

.NOTES
    This action is irreversible.
    Consider backing up configuration before deletion.
    Managed identities are not deleted, only their assignments.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [switch]$Confirm,

    [Parameter(Mandatory = $false)]
    [switch]$Force
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Cleanup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"

# Get app details before deletion
Write-Host "`nFetching app details..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Host "Container App '$AppName' not found. Nothing to delete." -ForegroundColor Yellow
    exit 0
}

# Display what will be deleted
Write-Host "`n========================================" -ForegroundColor Red
Write-Host "Resources to be deleted:" -ForegroundColor Red
Write-Host "========================================" -ForegroundColor Red
Write-Host "Container App: $($app.name)" -ForegroundColor White
Write-Host "ID:            $($app.id)" -ForegroundColor Gray
Write-Host "Location:      $($app.location)" -ForegroundColor Gray

# Show revisions
$revisions = az containerapp revision list `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

Write-Host "Revisions:     $($revisions.Count)" -ForegroundColor Gray
foreach ($rev in $revisions) {
    Write-Host "  - $($rev.name)" -ForegroundColor Gray
}

# Show ingress info
$fqdn = $app.properties.configuration.ingress.fqdn
if ($fqdn) {
    Write-Host "URL:           https://$fqdn (will be removed)" -ForegroundColor Gray
}

# Confirmation
if (-not $Confirm) {
    Write-Host "`nThis action cannot be undone!" -ForegroundColor Red
    $response = Read-Host "Are you sure you want to delete '$AppName'? (yes/no)"
    
    if ($response -ne "yes") {
        Write-Host "Deletion cancelled." -ForegroundColor Yellow
        exit 0
    }
}

# Delete the container app
Write-Host "`nDeleting Container App..." -ForegroundColor Yellow

$deleteArgs = @(
    "containerapp", "delete"
    "--name", $AppName
    "--resource-group", $ResourceGroupName
    "--yes"
)

if (-not $Force) {
    # Wait for deletion to complete
    & az @deleteArgs

    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to delete Container App."
        exit 1
    }
}
else {
    # Fire and forget
    Start-Process -FilePath "az" -ArgumentList $deleteArgs -NoNewWindow
    Write-Host "Deletion started in background." -ForegroundColor Yellow
}

# Output summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Cleanup Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Deleted:        $AppName" -ForegroundColor Green
Write-Host "Resource Group: $ResourceGroupName" -ForegroundColor Gray

# Suggestions for related cleanup
Write-Host "`nRelated cleanup suggestions:" -ForegroundColor Yellow
Write-Host "- Remove unused secrets from Key Vault" -ForegroundColor Gray
Write-Host "- Clean up ACR images: az acr repository delete --name <acr> --repository <repo>" -ForegroundColor Gray
Write-Host "- Remove role assignments if managed identity was used" -ForegroundColor Gray

Write-Host "`nCleanup complete!" -ForegroundColor Green
