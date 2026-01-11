<#
.SYNOPSIS
    Deploy a container to Azure Container Apps.

.DESCRIPTION
    Creates a new Container App or updates an existing one.
    Configures ingress, scaling, resources, and environment variables.
    Use this for initial deployment; use update-container-image.ps1 for image updates.

.PARAMETER AppName
    Required. Name of the Container App.
    Convention: {service-name} (e.g., user-service, lead-service)

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container Apps environment.

.PARAMETER EnvironmentName
    Required. Name of the Container Apps environment.

.PARAMETER Image
    Required. Full image path including registry.
    Example: acrleadsheetdev.azurecr.io/user-service:latest

.PARAMETER TargetPort
    Required. Port the container listens on.
    Common values: 80 (old .NET), 8080 (.NET 8+)

.PARAMETER IngressType
    Optional. Ingress visibility.
    Default: internal
    Options: internal, external, none
    - internal: Only accessible within the environment
    - external: Publicly accessible
    - none: No HTTP ingress

.PARAMETER MinReplicas
    Optional. Minimum number of replicas.
    Default: 0 (scale to zero)
    Set to 1 for always-on services (e.g., UserService)

.PARAMETER MaxReplicas
    Optional. Maximum number of replicas.
    Default: 3

.PARAMETER Cpu
    Optional. CPU cores allocated.
    Default: 0.25
    Options: 0.25, 0.5, 0.75, 1.0, 1.25, 1.5, 1.75, 2.0

.PARAMETER Memory
    Optional. Memory allocated.
    Default: 0.5Gi
    Options: 0.5Gi, 1.0Gi, 1.5Gi, 2.0Gi, 3.0Gi, 3.5Gi, 4.0Gi

.PARAMETER EnvironmentVariables
    Optional. Environment variables as hashtable.
    Example: @{ASPNETCORE_ENVIRONMENT="Production"; DB_HOST="server.postgres.database.azure.com"}

.PARAMETER RegistryServer
    Optional. Container registry server.
    If not provided, extracted from Image parameter.

.PARAMETER RegistryUsername
    Optional. Registry username for authentication.
    Required if not using managed identity.

.PARAMETER RegistryPassword
    Optional. Registry password for authentication.
    Required if not using managed identity.

.EXAMPLE
    # Deploy with defaults
    .\deploy-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -EnvironmentName "leadsheet-dev-env" -Image "acrleadsheetdev.azurecr.io/user-service:latest" -TargetPort 8080

.EXAMPLE
    # Deploy with environment variables
    $envVars = @{
        ASPNETCORE_ENVIRONMENT = "Production"
        ConnectionStrings__UserDbContext = "Host=server.postgres.database.azure.com;Database=users"
    }
    .\deploy-container.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -EnvironmentName "leadsheet-dev-env" -Image "acrleadsheetdev.azurecr.io/user-service:latest" -TargetPort 8080 -EnvironmentVariables $envVars -IngressType "internal" -MinReplicas 1

.NOTES
    First deployment creates the app; subsequent runs update configuration.
    For image-only updates, use update-container-image.ps1.
    Environment variables containing secrets should use Key Vault references.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $true)]
    [string]$EnvironmentName,

    [Parameter(Mandatory = $true)]
    [string]$Image,

    [Parameter(Mandatory = $true)]
    [int]$TargetPort,

    [Parameter(Mandatory = $false)]
    [ValidateSet("internal", "external", "none")]
    [string]$IngressType = "internal",

    [Parameter(Mandatory = $false)]
    [int]$MinReplicas = 0,

    [Parameter(Mandatory = $false)]
    [int]$MaxReplicas = 3,

    [Parameter(Mandatory = $false)]
    [ValidateSet("0.25", "0.5", "0.75", "1.0", "1.25", "1.5", "1.75", "2.0")]
    [string]$Cpu = "0.25",

    [Parameter(Mandatory = $false)]
    [ValidateSet("0.5Gi", "1.0Gi", "1.5Gi", "2.0Gi", "3.0Gi", "3.5Gi", "4.0Gi")]
    [string]$Memory = "0.5Gi",

    [Parameter(Mandatory = $false)]
    [hashtable]$EnvironmentVariables = @{},

    [Parameter(Mandatory = $false)]
    [string]$RegistryServer,

    [Parameter(Mandatory = $false)]
    [string]$RegistryUsername,

    [Parameter(Mandatory = $false)]
    [string]$RegistryPassword
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Deployment" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Environment:    $EnvironmentName"
Write-Host "Image:          $Image"
Write-Host "Target Port:    $TargetPort"
Write-Host "Ingress:        $IngressType"
Write-Host "Replicas:       $MinReplicas - $MaxReplicas"
Write-Host "Resources:      $Cpu CPU, $Memory memory"

# Extract registry from image if not provided
if (-not $RegistryServer) {
    $RegistryServer = $Image.Split('/')[0]
}

# Check if app exists
Write-Host "`nChecking if Container App exists..." -ForegroundColor Yellow
$existingApp = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

# Build environment variables string
$envVarsString = @()
if ($EnvironmentVariables.Count -gt 0) {
    foreach ($key in $EnvironmentVariables.Keys) {
        $value = $EnvironmentVariables[$key]
        # Escape special characters in values
        $escapedValue = $value -replace '"', '\"'
        $envVarsString += "$key=`"$escapedValue`""
    }
}

if ($existingApp) {
    Write-Host "Container App exists. Updating..." -ForegroundColor Yellow
    
    $updateArgs = @(
        "containerapp", "update"
        "--name", $AppName
        "--resource-group", $ResourceGroupName
        "--image", $Image
        "--min-replicas", $MinReplicas
        "--max-replicas", $MaxReplicas
        "--cpu", $Cpu
        "--memory", $Memory
    )
    
    if ($envVarsString.Count -gt 0) {
        $updateArgs += "--set-env-vars"
        $updateArgs += $envVarsString
    }
    
    & az @updateArgs
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to update Container App."
        exit 1
    }
    
    Write-Host "Container App updated successfully!" -ForegroundColor Green
}
else {
    Write-Host "Creating new Container App..." -ForegroundColor Yellow
    
    $createArgs = @(
        "containerapp", "create"
        "--name", $AppName
        "--resource-group", $ResourceGroupName
        "--environment", $EnvironmentName
        "--image", $Image
        "--target-port", $TargetPort
        "--min-replicas", $MinReplicas
        "--max-replicas", $MaxReplicas
        "--cpu", $Cpu
        "--memory", $Memory
        "--registry-server", $RegistryServer
    )
    
    # Add ingress
    if ($IngressType -ne "none") {
        $createArgs += "--ingress", $IngressType
    }
    
    # Add registry credentials if provided
    if ($RegistryUsername -and $RegistryPassword) {
        $createArgs += "--registry-username", $RegistryUsername
        $createArgs += "--registry-password", $RegistryPassword
    }
    
    # Add environment variables
    if ($envVarsString.Count -gt 0) {
        $createArgs += "--env-vars"
        $createArgs += $envVarsString
    }
    
    & az @createArgs
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create Container App."
        exit 1
    }
    
    Write-Host "Container App created successfully!" -ForegroundColor Green
}

# Get app details
Write-Host "`nRetrieving app details..." -ForegroundColor Yellow

$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json | ConvertFrom-Json

# Get FQDN
$fqdn = $app.properties.configuration.ingress.fqdn
$url = if ($fqdn) { "https://$fqdn" } else { "No ingress configured" }

# Output app details
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Container App Details" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:     $($app.name)" -ForegroundColor White
Write-Host "State:    $($app.properties.provisioningState)" -ForegroundColor White
Write-Host "Running:  $($app.properties.runningStatus)" -ForegroundColor White
Write-Host "URL:      $url" -ForegroundColor White
Write-Host "Revision: $($app.properties.latestRevisionName)" -ForegroundColor White

# Show environment variables (without values for security)
if ($EnvironmentVariables.Count -gt 0) {
    Write-Host "`nEnvironment Variables:" -ForegroundColor Yellow
    foreach ($key in $EnvironmentVariables.Keys) {
        Write-Host "  - $key" -ForegroundColor Gray
    }
}

# Output for pipeline use
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deployment Output:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "APP_URL=$url"
Write-Host "APP_FQDN=$fqdn"
Write-Host "APP_REVISION=$($app.properties.latestRevisionName)"

Write-Host "`nContainer App deployment complete!" -ForegroundColor Green

return @{
    AppName    = $AppName
    Fqdn       = $fqdn
    Url        = $url
    Revision   = $app.properties.latestRevisionName
    ResourceId = $app.id
}
