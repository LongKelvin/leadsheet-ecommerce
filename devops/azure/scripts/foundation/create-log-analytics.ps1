<#
.SYNOPSIS
    Create Azure Log Analytics workspace for container monitoring.

.DESCRIPTION
    Creates a Log Analytics workspace required by Azure Container Apps.
    Container Apps use this for centralized logging and metrics.
    Also useful for Application Insights and diagnostic logs.

.PARAMETER WorkspaceName
    Required. Name of the Log Analytics workspace.
    Convention: log-{project}-{environment} (e.g., log-leadsheet-dev)

.PARAMETER ResourceGroupName
    Required. The resource group to create the workspace in.

.PARAMETER Location
    Required. Azure region for the workspace.
    Should match your Container Apps environment region.

.PARAMETER RetentionDays
    Optional. Data retention period in days.
    Default: 30 (minimum for free tier)
    Range: 30-730 days

.PARAMETER Sku
    Optional. Pricing tier.
    Default: PerGB2018 (pay-as-you-go, most common)
    Options: Free, PerGB2018, PerNode, Premium, Standalone, Standard

.EXAMPLE
    # Create workspace with defaults
    .\create-log-analytics.ps1 -WorkspaceName "log-leadsheet-dev" -ResourceGroupName "rg-leadsheet-dev" -Location "japaneast"

.EXAMPLE
    # Create with 90-day retention
    .\create-log-analytics.ps1 -WorkspaceName "log-leadsheet-prod" -ResourceGroupName "rg-leadsheet-prod" -Location "japaneast" -RetentionDays 90

.NOTES
    Idempotent - creates if not exists, validates if exists.
    Workspace ID and Key are required for Container Apps environment.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$WorkspaceName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Location,

    [Parameter(Mandatory = $false)]
    [ValidateRange(30, 730)]
    [int]$RetentionDays = 30,

    [Parameter(Mandatory = $false)]
    [ValidateSet("Free", "PerGB2018", "PerNode", "Premium", "Standalone", "Standard")]
    [string]$Sku = "PerGB2018"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Log Analytics Workspace Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Workspace:      $WorkspaceName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Location:       $Location"
Write-Host "Retention:      $RetentionDays days"
Write-Host "SKU:            $Sku"

# Check if workspace exists
Write-Host "`nChecking if workspace exists..." -ForegroundColor Yellow
$existingWorkspace = az monitor log-analytics workspace show `
    --workspace-name $WorkspaceName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if ($existingWorkspace) {
    Write-Host "Log Analytics workspace already exists." -ForegroundColor Green
    
    # Update retention if different
    if ($existingWorkspace.retentionInDays -ne $RetentionDays) {
        Write-Host "Updating retention to $RetentionDays days..." -ForegroundColor Yellow
        az monitor log-analytics workspace update `
            --workspace-name $WorkspaceName `
            --resource-group $ResourceGroupName `
            --retention-time $RetentionDays `
            --output none
    }
}
else {
    Write-Host "Creating Log Analytics workspace..." -ForegroundColor Yellow
    
    az monitor log-analytics workspace create `
        --workspace-name $WorkspaceName `
        --resource-group $ResourceGroupName `
        --location $Location `
        --retention-time $RetentionDays `
        --sku $Sku `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create Log Analytics workspace."
        exit 1
    }
    
    Write-Host "Log Analytics workspace created successfully!" -ForegroundColor Green
}

# Get workspace details
Write-Host "`nRetrieving workspace details..." -ForegroundColor Yellow

$workspace = az monitor log-analytics workspace show `
    --workspace-name $WorkspaceName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

# Get workspace ID (Customer ID) and Key
$workspaceId = $workspace.customerId
$workspaceKey = az monitor log-analytics workspace get-shared-keys `
    --workspace-name $WorkspaceName `
    --resource-group $ResourceGroupName `
    --query primarySharedKey `
    --output tsv

# Output workspace details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Log Analytics Workspace Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:          $($workspace.name)" -ForegroundColor White
Write-Host "Location:      $($workspace.location)" -ForegroundColor White
Write-Host "Workspace ID:  $workspaceId" -ForegroundColor White
Write-Host "Retention:     $($workspace.retentionInDays) days" -ForegroundColor White
Write-Host "SKU:           $($workspace.sku.name)" -ForegroundColor White
Write-Host "State:         $($workspace.provisioningState)" -ForegroundColor White

# Security note about the key
Write-Host "`nWorkspace Key: ******* (use -Verbose to see)" -ForegroundColor Yellow
Write-Verbose "Workspace Key: $workspaceKey"

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables for Container Apps:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "LOG_ANALYTICS_WORKSPACE_ID=$workspaceId"
Write-Host "LOG_ANALYTICS_WORKSPACE_NAME=$WorkspaceName"
Write-Host "# LOG_ANALYTICS_WORKSPACE_KEY stored securely - retrieve via:"
Write-Host "# az monitor log-analytics workspace get-shared-keys --workspace-name $WorkspaceName --resource-group $ResourceGroupName --query primarySharedKey -o tsv"

# Return object for script chaining
$result = @{
    WorkspaceName = $WorkspaceName
    WorkspaceId   = $workspaceId
    ResourceId    = $workspace.id
    Location      = $workspace.location
}

Write-Host "`nLog Analytics setup complete!" -ForegroundColor Green

return $result
