<#
.SYNOPSIS
    Create or validate an Azure Resource Group.

.DESCRIPTION
    Creates a new resource group if it doesn't exist.
    If it exists, validates and outputs its properties.
    Supports tagging for cost tracking and environment identification.

.PARAMETER ResourceGroupName
    Required. The name of the resource group.
    Convention: rg-{project}-{environment} (e.g., rg-leadsheet-dev)

.PARAMETER Location
    Required. Azure region for the resource group.
    Examples: japaneast, southeastasia, westeurope

.PARAMETER Environment
    Optional. Environment tag (dev, staging, prod).
    Used for cost tracking and resource organization.

.PARAMETER Project
    Optional. Project name tag.
    Default: leadsheet

.PARAMETER Tags
    Optional. Additional tags as hashtable.
    Example: @{Owner="team@company.com"; CostCenter="12345"}

.EXAMPLE
    # Create dev resource group in Japan East
    .\create-resource-group.ps1 -ResourceGroupName "rg-leadsheet-dev" -Location "japaneast" -Environment "dev"

.EXAMPLE
    # Create with custom tags
    .\create-resource-group.ps1 -ResourceGroupName "rg-leadsheet-prod" -Location "southeastasia" -Environment "prod" -Tags @{Owner="devops@company.com"}

.NOTES
    Idempotent - safe to run multiple times.
    Uses az group create which handles exists/not-exists automatically.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^rg-[a-z0-9-]+$')]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Location,

    [Parameter(Mandatory = $false)]
    [ValidateSet("dev", "staging", "prod")]
    [string]$Environment = "dev",

    [Parameter(Mandatory = $false)]
    [string]$Project = "leadsheet",

    [Parameter(Mandatory = $false)]
    [hashtable]$Tags = @{}
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure Resource Group Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Location:       $Location"
Write-Host "Environment:    $Environment"

# Build tags
$allTags = @{
    Environment = $Environment
    Project     = $Project
    ManagedBy   = "azure-cli"
    CreatedDate = (Get-Date -Format "yyyy-MM-dd")
}

# Merge additional tags
foreach ($key in $Tags.Keys) {
    $allTags[$key] = $Tags[$key]
}

# Convert tags to Azure CLI format
$tagString = ($allTags.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join " "

# Check if resource group exists
Write-Host "`nChecking if resource group exists..." -ForegroundColor Yellow
$existingRg = az group show --name $ResourceGroupName --output json 2>$null | ConvertFrom-Json

if ($existingRg) {
    Write-Host "Resource group already exists." -ForegroundColor Green
    
    # Update tags if different
    Write-Host "Updating tags..." -ForegroundColor Yellow
    az group update --name $ResourceGroupName --tags $tagString.Split(" ") --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "Failed to update tags, but resource group exists."
    }
}
else {
    Write-Host "Creating resource group..." -ForegroundColor Yellow
    
    az group create `
        --name $ResourceGroupName `
        --location $Location `
        --tags $tagString.Split(" ") `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create resource group."
        exit 1
    }
    
    Write-Host "Resource group created successfully!" -ForegroundColor Green
}

# Output resource group details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Resource Group Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$rgDetails = az group show --name $ResourceGroupName --output json | ConvertFrom-Json

Write-Host "Name:     $($rgDetails.name)" -ForegroundColor White
Write-Host "Location: $($rgDetails.location)" -ForegroundColor White
Write-Host "ID:       $($rgDetails.id)" -ForegroundColor White
Write-Host "State:    $($rgDetails.properties.provisioningState)" -ForegroundColor White

Write-Host "`nTags:" -ForegroundColor White
$rgDetails.tags.PSObject.Properties | ForEach-Object {
    Write-Host "  $($_.Name): $($_.Value)" -ForegroundColor Gray
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AZURE_RESOURCE_GROUP=$ResourceGroupName"
Write-Host "AZURE_LOCATION=$Location"

Write-Host "`nResource group setup complete!" -ForegroundColor Green
