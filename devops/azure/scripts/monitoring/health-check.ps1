<#
.SYNOPSIS
    Check health of Container App service endpoints.

.DESCRIPTION
    Performs HTTP health checks against Container App endpoints.
    Validates service is responding correctly.
    Useful for post-deployment verification.

.PARAMETER AppName
    Required. Name of the Container App.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER HealthPath
    Optional. Path to health endpoint.
    Default: /health
    Common alternatives: /healthz, /api/health, /ready

.PARAMETER ExpectedStatusCode
    Optional. Expected HTTP status code.
    Default: 200

.PARAMETER TimeoutSeconds
    Optional. Request timeout in seconds.
    Default: 30

.PARAMETER RetryCount
    Optional. Number of retry attempts.
    Default: 3

.PARAMETER RetryDelaySeconds
    Optional. Delay between retries.
    Default: 5

.EXAMPLE
    # Basic health check
    .\health-check.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev"

.EXAMPLE
    # Check custom health path
    .\health-check.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -HealthPath "/api/health"

.EXAMPLE
    # Check with retries
    .\health-check.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -RetryCount 5 -RetryDelaySeconds 10

.NOTES
    Requires the Container App to have external or internal ingress configured.
    For internal apps, may need to run from within the Container Apps environment.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [string]$HealthPath = "/health",

    [Parameter(Mandatory = $false)]
    [int]$ExpectedStatusCode = 200,

    [Parameter(Mandatory = $false)]
    [int]$TimeoutSeconds = 30,

    [Parameter(Mandatory = $false)]
    [int]$RetryCount = 3,

    [Parameter(Mandatory = $false)]
    [int]$RetryDelaySeconds = 5
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Health Check" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Health Path:    $HealthPath"
Write-Host "Expected Code:  $ExpectedStatusCode"

# Get app details
Write-Host "`nFetching app details..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found."
    exit 1
}

# Check ingress configuration
$ingress = $app.properties.configuration.ingress
if (-not $ingress) {
    Write-Error "Container App has no ingress configured. Cannot perform HTTP health check."
    exit 1
}

$fqdn = $ingress.fqdn
$isExternal = $ingress.external

Write-Host "FQDN:           $fqdn" -ForegroundColor White
Write-Host "External:       $isExternal" -ForegroundColor White

# Build health check URL
$healthUrl = "https://$fqdn$HealthPath"
Write-Host "`nHealth Check URL: $healthUrl" -ForegroundColor Yellow

# Perform health check with retries
$success = $false
$lastError = $null
$responseTime = $null
$statusCode = $null

for ($attempt = 1; $attempt -le $RetryCount; $attempt++) {
    Write-Host "`nAttempt $attempt of $RetryCount..." -ForegroundColor Gray
    
    try {
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        
        $response = Invoke-WebRequest `
            -Uri $healthUrl `
            -Method GET `
            -TimeoutSec $TimeoutSeconds `
            -UseBasicParsing `
            -ErrorAction Stop
        
        $stopwatch.Stop()
        $responseTime = $stopwatch.ElapsedMilliseconds
        $statusCode = $response.StatusCode
        
        Write-Host "  Status Code: $statusCode" -ForegroundColor $(if ($statusCode -eq $ExpectedStatusCode) { "Green" } else { "Yellow" })
        Write-Host "  Response Time: ${responseTime}ms" -ForegroundColor Gray
        
        if ($statusCode -eq $ExpectedStatusCode) {
            $success = $true
            break
        }
        else {
            $lastError = "Unexpected status code: $statusCode (expected $ExpectedStatusCode)"
        }
    }
    catch {
        $lastError = $_.Exception.Message
        Write-Host "  Error: $lastError" -ForegroundColor Red
        
        # Check for specific error types
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
            Write-Host "  HTTP Status: $statusCode" -ForegroundColor Red
        }
    }
    
    if ($attempt -lt $RetryCount -and -not $success) {
        Write-Host "  Retrying in $RetryDelaySeconds seconds..." -ForegroundColor Yellow
        Start-Sleep -Seconds $RetryDelaySeconds
    }
}

# Output results
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Health Check Results" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

if ($success) {
    Write-Host "Status:       HEALTHY" -ForegroundColor Green
    Write-Host "Status Code:  $statusCode" -ForegroundColor White
    Write-Host "Response Time: ${responseTime}ms" -ForegroundColor White
    
    # Performance classification
    $perfClass = if ($responseTime -lt 100) { "Excellent" }
                 elseif ($responseTime -lt 500) { "Good" }
                 elseif ($responseTime -lt 1000) { "Acceptable" }
                 else { "Slow" }
    
    Write-Host "Performance:  $perfClass" -ForegroundColor $(if ($perfClass -eq "Slow") { "Yellow" } else { "Green" })
}
else {
    Write-Host "Status:       UNHEALTHY" -ForegroundColor Red
    Write-Host "Last Error:   $lastError" -ForegroundColor Red
    Write-Host "Status Code:  $statusCode" -ForegroundColor Red
    
    # Troubleshooting suggestions
    Write-Host "`nTroubleshooting:" -ForegroundColor Yellow
    Write-Host "1. Check container logs: az containerapp logs show --name $AppName --resource-group $ResourceGroupName" -ForegroundColor Gray
    Write-Host "2. Verify revision is healthy: az containerapp revision list --name $AppName --resource-group $ResourceGroupName -o table" -ForegroundColor Gray
    Write-Host "3. Check ingress configuration: az containerapp ingress show --name $AppName --resource-group $ResourceGroupName" -ForegroundColor Gray
    
    exit 1
}

# Additional checks for OpenID discovery (UserService)
if ($HealthPath -eq "/health" -or $AppName -like "*user*") {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Additional Checks" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    
    # Check OpenID discovery endpoint
    $discoveryUrl = "https://$fqdn/.well-known/openid-configuration"
    Write-Host "Checking OpenID Discovery: $discoveryUrl" -ForegroundColor Yellow
    
    try {
        $discoveryResponse = Invoke-WebRequest -Uri $discoveryUrl -Method GET -TimeoutSec 10 -UseBasicParsing -ErrorAction SilentlyContinue
        if ($discoveryResponse.StatusCode -eq 200) {
            Write-Host "  OpenID Discovery: OK" -ForegroundColor Green
        }
    }
    catch {
        Write-Host "  OpenID Discovery: Not available (may not be an auth service)" -ForegroundColor Gray
    }
}

Write-Host "`nHealth check complete!" -ForegroundColor Green

return @{
    AppName      = $AppName
    Healthy      = $success
    StatusCode   = $statusCode
    ResponseTime = $responseTime
    Url          = $healthUrl
}
