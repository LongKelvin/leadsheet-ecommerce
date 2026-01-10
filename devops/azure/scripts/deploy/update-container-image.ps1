<#
.SYNOPSIS
    Update Container App with a new image.

.DESCRIPTION
    Updates an existing Container App to use a new image version.
    Does NOT recreate infrastructure - only updates the image.
    Creates a new revision which receives 100% traffic.

.PARAMETER AppName
    Required. Name of the Container App.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER Image
    Required. Full image path including registry and tag.
    Example: acrleadsheetdev.azurecr.io/user-service:v1.2.0

.PARAMETER WaitForDeployment
    Optional. Wait for the new revision to be ready.
    Default: $true

.PARAMETER TimeoutSeconds
    Optional. Timeout for waiting on revision readiness.
    Default: 300 (5 minutes)

.EXAMPLE
    # Update to latest tag
    .\update-container-image.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Image "acrleadsheetdev.azurecr.io/user-service:latest"

.EXAMPLE
    # Update to specific version
    .\update-container-image.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Image "acrleadsheetdev.azurecr.io/user-service:v1.2.0"

.EXAMPLE
    # Update without waiting
    .\update-container-image.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Image "acrleadsheetdev.azurecr.io/user-service:latest" -WaitForDeployment:$false

.NOTES
    Use this for image-only updates. For configuration changes, use deploy-container.ps1.
    New revision receives 100% traffic immediately (no blue-green by default).
    Old revisions are retained and can be reactivated if needed.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Image,

    [Parameter(Mandatory = $false)]
    [bool]$WaitForDeployment = $true,

    [Parameter(Mandatory = $false)]
    [int]$TimeoutSeconds = 300
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Image Update" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "New Image:      $Image"

# Verify app exists
Write-Host "`nVerifying Container App exists..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found in resource group '$ResourceGroupName'"
    exit 1
}

$currentImage = $app.properties.template.containers[0].image
$currentRevision = $app.properties.latestRevisionName

Write-Host "Current Image:    $currentImage" -ForegroundColor Gray
Write-Host "Current Revision: $currentRevision" -ForegroundColor Gray

# Check if image is the same
if ($currentImage -eq $Image) {
    Write-Host "`nImage is the same. Forcing new revision..." -ForegroundColor Yellow
}

# Update the container app
Write-Host "`nUpdating Container App with new image..." -ForegroundColor Yellow

az containerapp update `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --image $Image `
    --output none

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to update Container App."
    exit 1
}

Write-Host "Update initiated!" -ForegroundColor Green

# Wait for deployment if requested
if ($WaitForDeployment) {
    Write-Host "`nWaiting for new revision to be ready..." -ForegroundColor Yellow
    
    $startTime = Get-Date
    $ready = $false
    
    while (-not $ready -and ((Get-Date) - $startTime).TotalSeconds -lt $TimeoutSeconds) {
        Start-Sleep -Seconds 5
        
        $app = az containerapp show `
            --name $AppName `
            --resource-group $ResourceGroupName `
            --output json | ConvertFrom-Json
        
        $newRevision = $app.properties.latestRevisionName
        $provisioningState = $app.properties.provisioningState
        $runningStatus = $app.properties.runningStatus
        
        if ($newRevision -ne $currentRevision -and $provisioningState -eq "Succeeded") {
            # Check revision health
            $revision = az containerapp revision show `
                --name $AppName `
                --revision $newRevision `
                --resource-group $ResourceGroupName `
                --output json | ConvertFrom-Json
            
            $healthState = $revision.properties.healthState
            
            Write-Host "Revision: $newRevision, State: $provisioningState, Health: $healthState" -ForegroundColor Gray
            
            if ($healthState -eq "Healthy") {
                $ready = $true
            }
        }
        else {
            Write-Host "Waiting... State: $provisioningState, Running: $runningStatus" -ForegroundColor Gray
        }
    }
    
    if (-not $ready) {
        Write-Warning "Timeout waiting for revision to be ready. Check logs for issues."
    }
    else {
        Write-Host "New revision is healthy!" -ForegroundColor Green
    }
}

# Get final app state
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

$newRevision = $app.properties.latestRevisionName
$fqdn = $app.properties.configuration.ingress.fqdn
$url = if ($fqdn) { "https://$fqdn" } else { "No ingress configured" }

# Output results
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Update Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName" -ForegroundColor White
Write-Host "New Image:      $Image" -ForegroundColor White
Write-Host "New Revision:   $newRevision" -ForegroundColor White
Write-Host "Old Revision:   $currentRevision" -ForegroundColor Gray
Write-Host "URL:            $url" -ForegroundColor White
Write-Host "State:          $($app.properties.provisioningState)" -ForegroundColor White

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deployment Output:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "APP_REVISION=$newRevision"
Write-Host "PREVIOUS_REVISION=$currentRevision"

# Rollback command
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Rollback Command (if needed):" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "az containerapp revision activate --name $AppName --resource-group $ResourceGroupName --revision $currentRevision"

Write-Host "`nImage update complete!" -ForegroundColor Green

return @{
    AppName      = $AppName
    NewRevision  = $newRevision
    OldRevision  = $currentRevision
    Image        = $Image
    Url          = $url
}
