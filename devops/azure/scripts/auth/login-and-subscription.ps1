<#
.SYNOPSIS
    Azure CLI login and subscription selection.

.DESCRIPTION
    Authenticates to Azure and optionally sets the active subscription.
    Validates login status and outputs account information.

.PARAMETER SubscriptionId
    Optional. The Azure subscription ID to set as active.
    If not provided, uses the current default subscription.

.PARAMETER TenantId
    Optional. The Azure AD tenant ID for authentication.
    Use this when you have access to multiple tenants.

.PARAMETER UseDeviceCode
    Switch. Use device code flow for authentication.
    Useful for headless environments or WSL.

.EXAMPLE
    # Interactive login with default subscription
    .\login-and-subscription.ps1

.EXAMPLE
    # Login and set specific subscription
    .\login-and-subscription.ps1 -SubscriptionId "12345678-1234-1234-1234-123456789abc"

.EXAMPLE
    # Login using device code (for headless/WSL)
    .\login-and-subscription.ps1 -UseDeviceCode

.NOTES
    This script is idempotent - safe to run multiple times.
    If already logged in with correct subscription, no action taken.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$SubscriptionId,

    [Parameter(Mandatory = $false)]
    [string]$TenantId,

    [Parameter(Mandatory = $false)]
    [switch]$UseDeviceCode
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure CLI Login and Subscription Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# Check if Azure CLI is installed
try {
    $azVersion = az version --output json | ConvertFrom-Json
    Write-Host "Azure CLI version: $($azVersion.'azure-cli')" -ForegroundColor Green
}
catch {
    Write-Error "Azure CLI is not installed. Install from: https://docs.microsoft.com/en-us/cli/azure/install-azure-cli"
    exit 1
}

# Check current login status
Write-Host "`nChecking current login status..." -ForegroundColor Yellow
$currentAccount = $null
try {
    $currentAccount = az account show --output json 2>$null | ConvertFrom-Json
}
catch {
    # Not logged in - this is expected, will login below
}

# Determine if login is needed
$needsLogin = $false
if (-not $currentAccount) {
    $needsLogin = $true
    Write-Host "Not currently logged in. Initiating login..." -ForegroundColor Yellow
}
elseif ($SubscriptionId -and $currentAccount.id -ne $SubscriptionId) {
    Write-Host "Logged in but different subscription. Will switch subscription." -ForegroundColor Yellow
}
elseif ($TenantId -and $currentAccount.tenantId -ne $TenantId) {
    $needsLogin = $true
    Write-Host "Logged in but different tenant. Re-authenticating..." -ForegroundColor Yellow
}
else {
    Write-Host "Already logged in to correct account." -ForegroundColor Green
}

# Perform login if needed
if ($needsLogin) {
    $loginArgs = @()
    
    if ($TenantId) {
        $loginArgs += "--tenant", $TenantId
    }
    
    if ($UseDeviceCode) {
        $loginArgs += "--use-device-code"
    }
    
    Write-Host "Executing: az login $($loginArgs -join ' ')" -ForegroundColor Gray
    
    if ($loginArgs.Count -gt 0) {
        az login @loginArgs
    }
    else {
        az login
    }
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Azure login failed with exit code $LASTEXITCODE"
        exit 1
    }
    
    Write-Host "Login successful!" -ForegroundColor Green
}

# Set subscription if specified
if ($SubscriptionId) {
    Write-Host "`nSetting active subscription to: $SubscriptionId" -ForegroundColor Yellow
    az account set --subscription $SubscriptionId
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to set subscription. Verify the subscription ID is correct and you have access."
        exit 1
    }
    
    Write-Host "Subscription set successfully!" -ForegroundColor Green
}

# Display current account information
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Current Azure Context" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$account = az account show --output json | ConvertFrom-Json

Write-Host "Subscription Name: $($account.name)" -ForegroundColor White
Write-Host "Subscription ID:   $($account.id)" -ForegroundColor White
Write-Host "Tenant ID:         $($account.tenantId)" -ForegroundColor White
Write-Host "User:              $($account.user.name)" -ForegroundColor White
Write-Host "State:             $($account.state)" -ForegroundColor White
Write-Host "Environment:       $($account.environmentName)" -ForegroundColor White

# Validate the subscription is enabled
if ($account.state -ne "Enabled") {
    Write-Warning "Subscription state is '$($account.state)' - some operations may fail."
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Environment Variables for CI/CD:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AZURE_SUBSCRIPTION_ID=$($account.id)"
Write-Host "AZURE_TENANT_ID=$($account.tenantId)"

Write-Host "`nAzure authentication complete!" -ForegroundColor Green
