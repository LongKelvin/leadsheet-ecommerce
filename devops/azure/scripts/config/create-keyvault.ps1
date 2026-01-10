<#
.SYNOPSIS
    Create Azure Key Vault for secrets management.

.DESCRIPTION
    Creates a Key Vault for storing sensitive configuration.
    Configures access policies and enables soft delete.
    Key Vault is the recommended way to manage secrets in Azure.

.PARAMETER VaultName
    Required. Name of the Key Vault (globally unique).
    Convention: kv-{project}-{environment} (e.g., kv-leadsheet-dev)
    Must be 3-24 characters, alphanumeric and hyphens.

.PARAMETER ResourceGroupName
    Required. The resource group to create the vault in.

.PARAMETER Location
    Required. Azure region for the vault.

.PARAMETER EnableRbac
    Optional. Use RBAC for access control instead of access policies.
    Default: $false (use access policies)
    Set to $true for production environments.

.PARAMETER EnableSoftDelete
    Optional. Enable soft delete for recovery.
    Default: $true (recommended)
    Deleted secrets are recoverable for 90 days.

.EXAMPLE
    # Create Key Vault with defaults
    .\create-keyvault.ps1 -VaultName "kv-leadsheet-dev" -ResourceGroupName "rg-leadsheet-dev" -Location "japaneast"

.EXAMPLE
    # Create with RBAC (recommended for production)
    .\create-keyvault.ps1 -VaultName "kv-leadsheet-prod" -ResourceGroupName "rg-leadsheet-prod" -Location "japaneast" -EnableRbac

.NOTES
    Key Vault names are globally unique.
    Soft delete is enabled by default and cannot be disabled after creation.
    For Container Apps, use managed identity to access Key Vault secrets.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[a-zA-Z][a-zA-Z0-9-]{1,22}[a-zA-Z0-9]$')]
    [string]$VaultName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$Location,

    [Parameter(Mandatory = $false)]
    [switch]$EnableRbac,

    [Parameter(Mandatory = $false)]
    [bool]$EnableSoftDelete = $true
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure Key Vault Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Vault Name:     $VaultName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Location:       $Location"
Write-Host "RBAC Enabled:   $EnableRbac"
Write-Host "Soft Delete:    $EnableSoftDelete"

# Check if vault exists
Write-Host "`nChecking if Key Vault exists..." -ForegroundColor Yellow
$existingVault = az keyvault show --name $VaultName --output json 2>$null | ConvertFrom-Json

if ($existingVault) {
    Write-Host "Key Vault already exists." -ForegroundColor Green
}
else {
    # Check if name is available (might be soft-deleted)
    Write-Host "Checking Key Vault name availability..." -ForegroundColor Yellow
    
    # Check for soft-deleted vault
    $deletedVault = az keyvault list-deleted --query "[?name=='$VaultName']" --output json 2>$null | ConvertFrom-Json
    
    if ($deletedVault -and $deletedVault.Count -gt 0) {
        Write-Host "Found soft-deleted vault. Purging..." -ForegroundColor Yellow
        az keyvault purge --name $VaultName --location $Location 2>$null
    }
    
    Write-Host "Creating Key Vault..." -ForegroundColor Yellow
    
    $createArgs = @(
        "keyvault", "create"
        "--name", $VaultName
        "--resource-group", $ResourceGroupName
        "--location", $Location
    )
    
    if ($EnableRbac) {
        $createArgs += "--enable-rbac-authorization"
    }
    
    if (-not $EnableSoftDelete) {
        Write-Warning "Soft delete is now required by Azure and cannot be disabled."
    }
    
    & az @createArgs
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create Key Vault."
        exit 1
    }
    
    Write-Host "Key Vault created successfully!" -ForegroundColor Green
}

# Get vault details
Write-Host "`nRetrieving vault details..." -ForegroundColor Yellow

$vault = az keyvault show --name $VaultName --output json | ConvertFrom-Json

# Output vault details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Key Vault Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:          $($vault.name)" -ForegroundColor White
Write-Host "Location:      $($vault.location)" -ForegroundColor White
Write-Host "Vault URI:     $($vault.properties.vaultUri)" -ForegroundColor White
Write-Host "Soft Delete:   $($vault.properties.enableSoftDelete)" -ForegroundColor White
Write-Host "RBAC:          $($vault.properties.enableRbacAuthorization)" -ForegroundColor White

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "KEY_VAULT_NAME=$VaultName"
Write-Host "KEY_VAULT_URI=$($vault.properties.vaultUri)"

# Show how to add secrets
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Add Secrets:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "az keyvault secret set --vault-name $VaultName --name 'secret-name' --value 'secret-value'"
Write-Host ""
Write-Host "# Or use set-secrets.ps1:"
Write-Host ".\set-secrets.ps1 -VaultName $VaultName -Secrets @{`"db-password`"=`"value`"}"

Write-Host "`nKey Vault setup complete!" -ForegroundColor Green

return @{
    VaultName  = $VaultName
    VaultUri   = $vault.properties.vaultUri
    ResourceId = $vault.id
}
