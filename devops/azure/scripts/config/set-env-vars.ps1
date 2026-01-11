<#
.SYNOPSIS
    Set environment variables on a Container App.

.DESCRIPTION
    Updates environment variables on an existing Container App.
    Use for non-secret configuration values.
    For secrets, use set-secrets.ps1 with Key Vault references.

.PARAMETER AppName
    Required. Name of the Container App.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER EnvironmentVariables
    Required. Environment variables as hashtable.
    Example: @{KEY1="value1"; KEY2="value2"}

.PARAMETER ReplaceAll
    Optional. Replace all existing env vars with new ones.
    Default: $false (merge with existing)

.EXAMPLE
    # Add/update environment variables
    $vars = @{
        ASPNETCORE_ENVIRONMENT = "Production"
        LOG_LEVEL = "Information"
    }
    .\set-env-vars.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -EnvironmentVariables $vars

.EXAMPLE
    # Load from file and apply
    $vars = Get-Content "env-vars.json" | ConvertFrom-Json -AsHashtable
    .\set-env-vars.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -EnvironmentVariables $vars

.NOTES
    Creates a new revision when env vars are updated.
    Existing env vars not in the hashtable are preserved (unless -ReplaceAll).
    Do NOT put secrets in environment variables - use Key Vault.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [hashtable]$EnvironmentVariables,

    [Parameter(Mandatory = $false)]
    [switch]$ReplaceAll
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Set Environment Variables" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Variables:      $($EnvironmentVariables.Count) to set"
Write-Host "Replace All:    $ReplaceAll"

# Verify app exists
Write-Host "`nVerifying Container App exists..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found."
    exit 1
}

# Show current env vars
$currentEnvVars = $app.properties.template.containers[0].env
Write-Host "Current environment variables: $($currentEnvVars.Count)" -ForegroundColor Gray

# Build env vars string for az cli
$envVarsArgs = @()
foreach ($key in $EnvironmentVariables.Keys) {
    $value = $EnvironmentVariables[$key]
    # Handle special characters in values
    $escapedValue = $value -replace '"', '\"'
    $envVarsArgs += "$key=$escapedValue"
}

# Display what will be set (without sensitive values)
Write-Host "`nEnvironment variables to set:" -ForegroundColor Yellow
foreach ($key in $EnvironmentVariables.Keys) {
    $value = $EnvironmentVariables[$key]
    # Mask potential secrets
    $displayValue = if ($key -match "password|secret|key|token|connectionstring" -and $value.Length -gt 4) {
        "****" + $value.Substring($value.Length - 4)
    }
    else {
        $value
    }
    Write-Host "  $key = $displayValue" -ForegroundColor Gray
}

# Update the container app
Write-Host "`nUpdating environment variables..." -ForegroundColor Yellow

if ($ReplaceAll) {
    # Replace all - need to use --replace-env-vars
    az containerapp update `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --replace-env-vars $envVarsArgs `
        --output none
}
else {
    # Merge with existing - use --set-env-vars
    az containerapp update `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --set-env-vars $envVarsArgs `
        --output none
}

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to update environment variables."
    exit 1
}

# Verify the update
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

$newEnvVars = $app.properties.template.containers[0].env
$newRevision = $app.properties.latestRevisionName

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Update Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "New Revision:   $newRevision" -ForegroundColor White
Write-Host "Env Vars Count: $($newEnvVars.Count)" -ForegroundColor White

Write-Host "`nEnvironment variables update complete!" -ForegroundColor Green

return @{
    AppName     = $AppName
    Revision    = $newRevision
    EnvVarCount = $newEnvVars.Count
}
