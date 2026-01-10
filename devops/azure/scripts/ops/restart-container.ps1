<#
.SYNOPSIS
    Restart a Container App by creating a new revision.

.DESCRIPTION
    Restarts a Container App by forcing a new revision deployment.
    Useful for applying config changes or recovering from stuck states.
    Does NOT change the container image - just restarts.

.PARAMETER AppName
    Required. Name of the Container App to restart.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER WaitForReady
    Optional. Wait for new revision to become healthy.
    Default: $true

.PARAMETER TimeoutSeconds
    Optional. Timeout waiting for healthy state.
    Default: 300 (5 minutes)

.EXAMPLE
    # Restart user-service
    .\restart-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev"

.EXAMPLE
    # Restart without waiting
    .\restart-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -WaitForReady:$false

.NOTES
    This creates a new revision with the same configuration.
    Old revisions are deactivated by default (single revision mode).
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [bool]$WaitForReady = $true,

    [Parameter(Mandatory = $false)]
    [int]$TimeoutSeconds = 300
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Restart" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"

# Get current app details
Write-Host "`nFetching current app state..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found."
    exit 1
}

$currentRevision = $app.properties.latestRevisionName
$currentImage = $app.properties.template.containers[0].image

Write-Host "Current Revision: $currentRevision" -ForegroundColor Gray
Write-Host "Current Image:    $currentImage" -ForegroundColor Gray

# Restart by creating new revision (no image change)
Write-Host "`nRestarting container..." -ForegroundColor Yellow

# Use revision copy with force new revision
$timestamp = Get-Date -Format "yyyyMMddHHmmss"
$revisionSuffix = "restart-$timestamp"

$result = az containerapp revision copy `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>&1

if ($LASTEXITCODE -ne 0) {
    Write-Host "Revision copy failed, trying update method..." -ForegroundColor Yellow
    
    # Alternative: Update with revision suffix to force new revision
    $result = az containerapp update `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --revision-suffix $revisionSuffix `
        --output json
}

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to restart container: $result"
    exit 1
}

Write-Host "New revision created successfully." -ForegroundColor Green

# Get new revision name
$updatedApp = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

$newRevision = $updatedApp.properties.latestRevisionName
Write-Host "New Revision: $newRevision" -ForegroundColor White

# Wait for healthy state
if ($WaitForReady) {
    Write-Host "`nWaiting for new revision to become healthy..." -ForegroundColor Yellow
    
    $startTime = Get-Date
    $healthy = $false
    
    while (-not $healthy) {
        $elapsed = (Get-Date) - $startTime
        if ($elapsed.TotalSeconds -gt $TimeoutSeconds) {
            Write-Error "Timeout waiting for revision to become healthy after $TimeoutSeconds seconds."
            exit 1
        }
        
        $revision = az containerapp revision show `
            --name $AppName `
            --resource-group $ResourceGroupName `
            --revision $newRevision `
            --output json | ConvertFrom-Json
        
        $healthState = $revision.properties.healthState
        $runningState = $revision.properties.runningState
        
        if ($healthState -eq "Healthy" -and $runningState -eq "Running") {
            $healthy = $true
        }
        else {
            Write-Host "  State: $healthState / $runningState (elapsed: $([math]::Round($elapsed.TotalSeconds))s)" -ForegroundColor Gray
            Start-Sleep -Seconds 5
        }
    }
    
    Write-Host "Revision is healthy!" -ForegroundColor Green
}

# Output summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Restart Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:         $AppName" -ForegroundColor White
Write-Host "Old Revision:     $currentRevision" -ForegroundColor Gray
Write-Host "New Revision:     $newRevision" -ForegroundColor Green
Write-Host "Image:            $currentImage" -ForegroundColor White

# Show URL
$fqdn = $updatedApp.properties.configuration.ingress.fqdn
if ($fqdn) {
    Write-Host "URL:              https://$fqdn" -ForegroundColor White
}

Write-Host "`nRestart complete!" -ForegroundColor Green
