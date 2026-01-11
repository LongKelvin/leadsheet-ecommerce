<#
.SYNOPSIS
    View Container App logs and monitoring information.

.DESCRIPTION
    Fetches container logs, deployment status, and can query Log Analytics.
    Essential for debugging and monitoring deployed services.

.PARAMETER AppName
    Required. Name of the Container App.

.PARAMETER ResourceGroupName
    Required. The resource group containing the Container App.

.PARAMETER LogType
    Optional. Type of logs to fetch.
    Default: console
    Options: console, system

.PARAMETER Tail
    Optional. Number of log lines to show.
    Default: 100

.PARAMETER Follow
    Optional. Stream logs in real-time.
    Default: $false

.PARAMETER Since
    Optional. Show logs since this duration.
    Examples: 1h, 30m, 1d

.PARAMETER ShowRevisions
    Optional. Show all revisions and their status.
    Default: $false

.PARAMETER LogAnalyticsQuery
    Optional. Custom KQL query for Log Analytics.
    Requires Log Analytics workspace to be configured.

.EXAMPLE
    # Get last 50 console logs
    .\logs-and-monitoring.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Tail 50

.EXAMPLE
    # Stream logs in real-time
    .\logs-and-monitoring.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Follow

.EXAMPLE
    # Get logs from last hour
    .\logs-and-monitoring.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -Since "1h"

.EXAMPLE
    # Show all revisions
    .\logs-and-monitoring.ps1 -AppName "user-service" -ResourceGroupName "rg-leadsheet-dev" -ShowRevisions

.NOTES
    For real-time debugging, use -Follow.
    For historical analysis, use Log Analytics queries.
    System logs include container start/stop events.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [ValidateSet("console", "system")]
    [string]$LogType = "console",

    [Parameter(Mandatory = $false)]
    [int]$Tail = 100,

    [Parameter(Mandatory = $false)]
    [switch]$Follow,

    [Parameter(Mandatory = $false)]
    [string]$Since,

    [Parameter(Mandatory = $false)]
    [switch]$ShowRevisions,

    [Parameter(Mandatory = $false)]
    [string]$LogAnalyticsQuery
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Container App Logs & Monitoring" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "App Name:       $AppName"
Write-Host "Resource Group: $ResourceGroupName"

# Get app details first
Write-Host "`nFetching app status..." -ForegroundColor Yellow
$app = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroupName `
    --output json 2>$null | ConvertFrom-Json

if (-not $app) {
    Write-Error "Container App '$AppName' not found."
    exit 1
}

# Display app status
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "App Status" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Name:          $($app.name)" -ForegroundColor White
Write-Host "State:         $($app.properties.provisioningState)" -ForegroundColor White
Write-Host "Running:       $($app.properties.runningStatus)" -ForegroundColor White
Write-Host "Revision:      $($app.properties.latestRevisionName)" -ForegroundColor White

$fqdn = $app.properties.configuration.ingress.fqdn
if ($fqdn) {
    Write-Host "URL:           https://$fqdn" -ForegroundColor White
}

# Show replicas info
$minReplicas = $app.properties.template.scale.minReplicas
$maxReplicas = $app.properties.template.scale.maxReplicas
Write-Host "Scale:         $minReplicas - $maxReplicas replicas" -ForegroundColor White

# Show revisions if requested
if ($ShowRevisions) {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Revisions" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    
    $revisions = az containerapp revision list `
        --name $AppName `
        --resource-group $ResourceGroupName `
        --output json | ConvertFrom-Json
    
    foreach ($revision in $revisions) {
        $name = $revision.name
        $active = $revision.properties.active
        $health = $revision.properties.healthState
        $traffic = $revision.properties.trafficWeight
        $created = $revision.properties.createdTime
        
        $statusColor = if ($health -eq "Healthy") { "Green" } elseif ($health -eq "Unhealthy") { "Red" } else { "Yellow" }
        
        Write-Host "`n$name" -ForegroundColor White
        Write-Host "  Active:  $active" -ForegroundColor Gray
        Write-Host "  Health:  $health" -ForegroundColor $statusColor
        Write-Host "  Traffic: $traffic%" -ForegroundColor Gray
        Write-Host "  Created: $created" -ForegroundColor Gray
    }
}

# Fetch logs
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Container Logs ($LogType)" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$logArgs = @(
    "containerapp", "logs", "show"
    "--name", $AppName
    "--resource-group", $ResourceGroupName
    "--type", $LogType
    "--tail", $Tail
)

if ($Follow) {
    $logArgs += "--follow"
    Write-Host "Streaming logs... (Ctrl+C to stop)" -ForegroundColor Yellow
}

if ($Since) {
    $logArgs += "--since", $Since
}

& az @logArgs

# Run Log Analytics query if provided
if ($LogAnalyticsQuery) {
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host "Log Analytics Query Results" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    
    # Get environment to find Log Analytics workspace
    $envName = $app.properties.managedEnvironmentId.Split('/')[-1]
    $env = az containerapp env show --name $envName --resource-group $ResourceGroupName --output json | ConvertFrom-Json
    
    Write-Host "Query: $LogAnalyticsQuery" -ForegroundColor Gray
    Write-Host "(Note: Log Analytics query execution requires additional configuration)" -ForegroundColor Yellow
}

# Common queries
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Useful Log Analytics Queries" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host @"
# Errors in last hour
ContainerAppConsoleLogs_CL
| where TimeGenerated > ago(1h)
| where ContainerAppName_s == "$AppName"
| where Log_s contains "error" or Log_s contains "Error"
| project TimeGenerated, Log_s
| order by TimeGenerated desc

# All logs from this app
ContainerAppConsoleLogs_CL
| where TimeGenerated > ago(1h)
| where ContainerAppName_s == "$AppName"
| project TimeGenerated, Log_s
| order by TimeGenerated desc
"@ -ForegroundColor Gray

Write-Host "`nLogs and monitoring complete!" -ForegroundColor Green
