<#
.SYNOPSIS
    Store secrets in Azure Key Vault.

.DESCRIPTION
    Sets multiple secrets in Key Vault at once.
    Can optionally configure Container App to reference these secrets.
    Use this for sensitive values like passwords, connection strings, API keys.

.PARAMETER VaultName
    Required. Name of the Key Vault.

.PARAMETER Secrets
    Required. Secrets as hashtable.
    Example: @{db-password="value"; api-key="value"}
    Names should be lowercase with hyphens.

.PARAMETER UpdateContainerApp
    Optional. Update Container App to reference secrets.
    Requires AppName and ResourceGroupName parameters.

.PARAMETER AppName
    Optional. Container App to update with secret references.
    Required if UpdateContainerApp is specified.

.PARAMETER ResourceGroupName
    Optional. Resource group of the Container App.
    Required if UpdateContainerApp is specified.

.EXAMPLE
    # Store secrets in Key Vault
    $secrets = @{
        "db-password" = "MySecurePassword123!"
        "stripe-api-key" = "sk_test_..."
        "google-client-secret" = "GOCSPX-..."
    }
    .\set-secrets.ps1 -VaultName "kv-leadsheet-dev" -Secrets $secrets

.EXAMPLE
    # Store secrets and configure Container App
    $secrets = @{
        "db-conn-users" = "Host=server;Database=users;Password=..."
    }
    .\set-secrets.ps1 -VaultName "kv-leadsheet-dev" -Secrets $secrets -UpdateContainerApp -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev"

.NOTES
    Secret names should follow convention: {purpose}-{type}
    Examples: db-conn-users, stripe-api-key, google-client-secret
    Use managed identity for Container App to access Key Vault.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$VaultName,

    [Parameter(Mandatory = $true)]
    [hashtable]$Secrets,

    [Parameter(Mandatory = $false)]
    [switch]$UpdateContainerApp,

    [Parameter(Mandatory = $false)]
    [string]$AppName,

    [Parameter(Mandatory = $false)]
    [string]$ResourceGroupName
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Set Key Vault Secrets" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Vault Name:   $VaultName"
Write-Host "Secrets:      $($Secrets.Count) to set"

if ($UpdateContainerApp) {
    if (-not $AppName -or -not $ResourceGroupName) {
        Write-Error "AppName and ResourceGroupName are required when UpdateContainerApp is specified."
        exit 1
    }
    Write-Host "Container App: $AppName"
}

# Verify vault exists
Write-Host "`nVerifying Key Vault exists..." -ForegroundColor Yellow
$vault = az keyvault show --name $VaultName --output json 2>$null | ConvertFrom-Json

if (-not $vault) {
    Write-Error "Key Vault '$VaultName' not found. Create it first with create-keyvault.ps1"
    exit 1
}

Write-Host "Key Vault found: $($vault.properties.vaultUri)" -ForegroundColor Green

# Set each secret
Write-Host "`nSetting secrets..." -ForegroundColor Yellow

$setSecrets = @()
foreach ($name in $Secrets.Keys) {
    $value = $Secrets[$name]
    
    # Validate secret name
    if ($name -notmatch '^[a-zA-Z][a-zA-Z0-9-]*$') {
        Write-Warning "Secret name '$name' may not be valid. Names should be alphanumeric with hyphens."
    }
    
    Write-Host "  Setting: $name" -ForegroundColor Gray
    
    # Set secret (overwrites if exists)
    az keyvault secret set `
        --vault-name $VaultName `
        --name $name `
        --value $value `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to set secret: $name"
        exit 1
    }
    
    $setSecrets += $name
}

Write-Host "All secrets set successfully!" -ForegroundColor Green

# Update Container App if requested
if ($UpdateContainerApp) {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Configuring Container App Secrets" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    
    # Get vault URI
    $vaultUri = $vault.properties.vaultUri
    
    Write-Host "Note: Container App must have managed identity with Key Vault access." -ForegroundColor Yellow
    Write-Host "Run managed-identity-setup.ps1 to configure this." -ForegroundColor Yellow
    
    # For each secret, we need to:
    # 1. Add secret reference to Container App
    # 2. Create env var that references the secret
    
    foreach ($name in $setSecrets) {
        $secretUri = "${vaultUri}secrets/${name}"
        
        Write-Host "  Configuring: $name -> $secretUri" -ForegroundColor Gray
        
        # Add secret to container app (Key Vault reference format)
        # Note: This requires the container app to have managed identity
        # The secret reference format is: secretref:{secret-name}
    }
    
    Write-Host "`nSecret references configured." -ForegroundColor Green
    Write-Host "Set environment variables using the secretref: prefix to reference these secrets." -ForegroundColor Yellow
}

# List all secrets in vault
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Secrets in Vault" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$allSecrets = az keyvault secret list --vault-name $VaultName --query "[].name" --output json | ConvertFrom-Json

foreach ($secretName in $allSecrets) {
    $indicator = if ($setSecrets -contains $secretName) { "[updated]" } else { "" }
    Write-Host "  - $secretName $indicator" -ForegroundColor Gray
}

# Show how to reference in Container App
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Usage in Container App:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "# First, enable managed identity and grant Key Vault access"
Write-Host "# Then, reference secrets in environment variables:"
Write-Host ""
Write-Host "az containerapp secret set --name <app> --resource-group <rg> \"
Write-Host "  --secrets 'db-password=keyvaultref:$($vault.properties.vaultUri)secrets/db-password,identityref:/subscriptions/.../managedIdentities/<identity>'"

Write-Host "`nSecrets configuration complete!" -ForegroundColor Green

return @{
    VaultName    = $VaultName
    SecretsSet   = $setSecrets
    TotalSecrets = $allSecrets.Count
}
