<#
.SYNOPSIS
    Configure managed identity for Container App.

.DESCRIPTION
    Enables system-assigned managed identity on a Container App.
    Grants access to Azure Container Registry and Key Vault.
    Managed identity is the secure way to access Azure resources without credentials.

.PARAMETER AppName
    Required. Name of the Container App.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER AcrName
    Optional. ACR name to grant pull access.
    Grants AcrPull role to the managed identity.

.PARAMETER KeyVaultName
    Optional. Key Vault name to grant secrets access.
    Grants Key Vault Secrets User role.

.PARAMETER AdditionalRoles
    Optional. Additional role assignments as array of hashtables.
    Example: @(@{Scope="/subscriptions/..."; Role="Reader"})

.EXAMPLE
    # Enable managed identity with ACR access
    .\managed-identity-setup.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -AcrName "acrleadsheetdev"

.EXAMPLE
    # Enable managed identity with ACR and Key Vault access
    .\managed-identity-setup.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -AcrName "acrleadsheetdev" -KeyVaultName "kv-leadsheet-dev"

.NOTES
    System-assigned identity is tied to the Container App lifecycle.
    Use user-assigned identity for shared access across multiple apps.
    Role assignments may take a few minutes to propagate.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [string]$AcrName,

    [Parameter(Mandatory = $false)]
    [string]$KeyVaultName,

    [Parameter(Mandatory = $false)]
    [hashtable[]]$AdditionalRoles = @()
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Managed Identity Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "ACR:            $(if ($AcrName) { $AcrName } else { 'Not specified' })"
Write-Host "Key Vault:      $(if ($KeyVaultName) { $KeyVaultName } else { 'Not specified' })"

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

# Check if managed identity is already enabled
$currentIdentity = $app.identity

if ($currentIdentity -and $currentIdentity.type -eq "SystemAssigned") {
    Write-Host "System-assigned managed identity already enabled." -ForegroundColor Green
    $principalId = $currentIdentity.principalId
}
else {
    # Enable system-assigned managed identity
    Write-Host "`nEnabling system-assigned managed identity..." -ForegroundColor Yellow
    
    az containerapp identity assign `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --system-assigned `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to enable managed identity."
        exit 1
    }
    
    # Get the principal ID
    $app = az containerapp show `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --output json | ConvertFrom-Json
    
    $principalId = $app.identity.principalId
    
    Write-Host "Managed identity enabled!" -ForegroundColor Green
}

Write-Host "Principal ID: $principalId" -ForegroundColor White

# Grant ACR pull access
if ($AcrName) {
    Write-Host "`nGranting ACR pull access..." -ForegroundColor Yellow
    
    # Get ACR resource ID
    $acr = az acr show --name $AcrName --output json | ConvertFrom-Json
    $acrId = $acr.id
    
    # Check if role already assigned
    $existingRole = az role assignment list `
        --assignee $principalId `
        --scope $acrId `
        --role "AcrPull" `
        --output json | ConvertFrom-Json
    
    if ($existingRole.Count -gt 0) {
        Write-Host "AcrPull role already assigned." -ForegroundColor Green
    }
    else {
        az role assignment create `
            --assignee $principalId `
            --scope $acrId `
            --role "AcrPull" `
            --output none
        
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "Failed to assign AcrPull role. May already exist or need propagation time."
        }
        else {
            Write-Host "AcrPull role assigned!" -ForegroundColor Green
        }
    }
    
    # Configure Container App to use managed identity for ACR
    Write-Host "Configuring Container App to use managed identity for ACR..." -ForegroundColor Yellow
    
    az containerapp registry set `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --server "$AcrName.azurecr.io" `
        --identity system `
        --output none
    
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "Failed to configure ACR with managed identity."
    }
    else {
        Write-Host "ACR configured with managed identity!" -ForegroundColor Green
    }
}

# Grant Key Vault access
if ($KeyVaultName) {
    Write-Host "`nGranting Key Vault access..." -ForegroundColor Yellow
    
    # Get Key Vault resource ID
    $kv = az keyvault show --name $KeyVaultName --output json | ConvertFrom-Json
    
    if ($kv.properties.enableRbacAuthorization) {
        # RBAC mode - assign role
        $kvId = $kv.id
        
        $existingRole = az role assignment list `
            --assignee $principalId `
            --scope $kvId `
            --role "Key Vault Secrets User" `
            --output json | ConvertFrom-Json
        
        if ($existingRole.Count -gt 0) {
            Write-Host "Key Vault Secrets User role already assigned." -ForegroundColor Green
        }
        else {
            az role assignment create `
                --assignee $principalId `
                --scope $kvId `
                --role "Key Vault Secrets User" `
                --output none
            
            if ($LASTEXITCODE -ne 0) {
                Write-Warning "Failed to assign Key Vault role."
            }
            else {
                Write-Host "Key Vault Secrets User role assigned!" -ForegroundColor Green
            }
        }
    }
    else {
        # Access policy mode
        az keyvault set-policy `
            --name $KeyVaultName `
            --object-id $principalId `
            --secret-permissions get list `
            --output none
        
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "Failed to set Key Vault access policy."
        }
        else {
            Write-Host "Key Vault access policy set!" -ForegroundColor Green
        }
    }
}

# Assign additional roles
if ($AdditionalRoles.Count -gt 0) {
    Write-Host "`nAssigning additional roles..." -ForegroundColor Yellow
    
    foreach ($roleAssignment in $AdditionalRoles) {
        $scope = $roleAssignment.Scope
        $role = $roleAssignment.Role
        
        Write-Host "  Assigning '$role' at scope: $scope" -ForegroundColor Gray
        
        az role assignment create `
            --assignee $principalId `
            --scope $scope `
            --role $role `
            --output none 2>$null
        
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "Failed to assign role '$role'. May already exist."
        }
    }
}

# Summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Managed Identity Configuration" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:     $AppName" -ForegroundColor White
Write-Host "Principal ID: $principalId" -ForegroundColor White
Write-Host "Identity Type: SystemAssigned" -ForegroundColor White

Write-Host "`nGranted Access:" -ForegroundColor Yellow
if ($AcrName) {
    Write-Host "  - ACR ($AcrName): AcrPull" -ForegroundColor Gray
}
if ($KeyVaultName) {
    Write-Host "  - Key Vault ($KeyVaultName): Secrets User" -ForegroundColor Gray
}
foreach ($role in $AdditionalRoles) {
    Write-Host "  - $($role.Role) at $($role.Scope)" -ForegroundColor Gray
}

Write-Host "`nNote: Role assignments may take a few minutes to propagate." -ForegroundColor Yellow

Write-Host "`nManaged identity setup complete!" -ForegroundColor Green

return @{
    AppName     = $AppName
    PrincipalId = $principalId
    IdentityType = "SystemAssigned"
}
