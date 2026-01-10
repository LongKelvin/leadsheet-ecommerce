<#
.SYNOPSIS
    Authenticate Docker with Azure Container Registry.

.DESCRIPTION
    Logs Docker into ACR using either Azure CLI token (recommended)
    or admin credentials. Required before pushing/pulling images.

.PARAMETER RegistryName
    Required. Name of the Azure Container Registry.

.PARAMETER UseAdminCredentials
    Optional. Use admin username/password instead of Azure CLI token.
    Default: $false (uses az acr login which is more secure)
    Set to $true for CI/CD pipelines without Azure CLI auth.

.EXAMPLE
    # Login using Azure CLI (recommended)
    .\acr-login.ps1 -RegistryName "acrleadsheetdev"

.EXAMPLE
    # Login using admin credentials (for CI/CD)
    .\acr-login.ps1 -RegistryName "acrleadsheetdev" -UseAdminCredentials

.NOTES
    Azure CLI method requires prior 'az login'.
    Admin credentials method requires admin user to be enabled on ACR.
    Token from 'az acr login' is valid for 3 hours.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$RegistryName,

    [Parameter(Mandatory = $false)]
    [switch]$UseAdminCredentials
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure Container Registry Login" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Registry: $RegistryName"
Write-Host "Method:   $(if ($UseAdminCredentials) { 'Admin Credentials' } else { 'Azure CLI Token' })"

# Verify Docker is running
Write-Host "`nChecking Docker daemon..." -ForegroundColor Yellow
try {
    docker info 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Docker returned non-zero exit code"
    }
    Write-Host "Docker is running." -ForegroundColor Green
}
catch {
    Write-Error "Docker is not running. Please start Docker Desktop and try again."
    exit 1
}

# Get registry login server
Write-Host "Retrieving registry details..." -ForegroundColor Yellow
$loginServer = az acr show --name $RegistryName --query loginServer --output tsv

if ($LASTEXITCODE -ne 0 -or -not $loginServer) {
    Write-Error "Failed to retrieve registry details. Ensure the registry exists and you have access."
    exit 1
}

Write-Host "Login Server: $loginServer" -ForegroundColor White

if ($UseAdminCredentials) {
    # Get admin credentials
    Write-Host "`nRetrieving admin credentials..." -ForegroundColor Yellow
    
    $credentials = az acr credential show --name $RegistryName --output json | ConvertFrom-Json
    
    if ($LASTEXITCODE -ne 0 -or -not $credentials) {
        Write-Error "Failed to retrieve admin credentials. Ensure admin user is enabled on the registry."
        exit 1
    }
    
    $username = $credentials.username
    $password = $credentials.passwords[0].value
    
    Write-Host "Logging into Docker with admin credentials..." -ForegroundColor Yellow
    
    # Use stdin for password to avoid it appearing in process list
    $password | docker login $loginServer -u $username --password-stdin
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Docker login failed with admin credentials."
        exit 1
    }
}
else {
    # Use Azure CLI for authentication (more secure)
    Write-Host "`nLogging into Docker via Azure CLI..." -ForegroundColor Yellow
    
    az acr login --name $RegistryName
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Docker login failed. Ensure you are logged into Azure CLI (run: az login)"
        exit 1
    }
}

Write-Host "`nDocker login successful!" -ForegroundColor Green

# Verify login by listing repositories
Write-Host "`nVerifying access to registry..." -ForegroundColor Yellow
$repos = az acr repository list --name $RegistryName --output json | ConvertFrom-Json

Write-Host "Access verified. Found $($repos.Count) repositories." -ForegroundColor Green

if ($repos.Count -gt 0) {
    Write-Host "`nExisting repositories:" -ForegroundColor White
    $repos | ForEach-Object { Write-Host "  - $_" -ForegroundColor Gray }
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Ready to push/pull images:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "docker push $loginServer/<image>:<tag>"
Write-Host "docker pull $loginServer/<image>:<tag>"

Write-Host "`nACR login complete!" -ForegroundColor Green

return @{
    LoginServer = $loginServer
    RegistryName = $RegistryName
}
