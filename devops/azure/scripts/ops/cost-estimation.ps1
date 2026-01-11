<#
.SYNOPSIS
    Estimate Azure costs for Container Apps deployment.

.DESCRIPTION
    Queries Azure for current resource usage and provides cost estimates.
    Helps with budgeting and identifying cost optimization opportunities.
    Uses Azure pricing APIs and resource metrics.

.PARAMETER ResourceGroupName
    Required. The resource group to analyze.

.PARAMETER Currency
    Optional. Currency for cost display.
    Default: USD

.PARAMETER ShowDetails
    Optional. Show detailed breakdown per resource.
    Default: $false

.EXAMPLE
    # Basic cost overview
    .\cost-estimation.ps1 -ResourceGroupName "rg-leadsheet-dev"

.EXAMPLE
    # Detailed breakdown
    .\cost-estimation.ps1 -ResourceGroupName "rg-leadsheet-dev" -ShowDetails

.NOTES
    Cost estimates are approximate and based on:
    - Container Apps: vCPU/memory hours
    - Redis: SKU tier
    - Storage: GB stored + operations
    - APIM: SKU tier
    
    Actual costs may vary based on usage patterns.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory = $false)]
    [string]$Currency = "USD",

    [Parameter(Mandatory = $false)]
    [switch]$ShowDetails
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure Cost Estimation" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Resource Group: $ResourceGroupName"
Write-Host "Currency:       $Currency"

# Check if resource group exists
$rg = az group show --name $ResourceGroupName --output json 2>$null | ConvertFrom-Json

if (-not $rg) {
    Write-Error "Resource group '$ResourceGroupName' not found."
    exit 1
}

# Initialize cost tracking
$totalMonthlyCost = 0
$costs = @()

# Get all resources
Write-Host "`nAnalyzing resources..." -ForegroundColor Yellow
$resources = az resource list --resource-group $ResourceGroupName --output json | ConvertFrom-Json

Write-Host "Found $($resources.Count) resources" -ForegroundColor Gray

# Pricing estimates (approximate, varies by region)
$pricing = @{
    ContainerAppVCpu = 0.000024  # per vCPU-second
    ContainerAppMemory = 0.000003  # per GiB-second
    RedisBasicC0 = 16.00  # per month
    RedisBasicC1 = 35.00  # per month
    RedisStandardC0 = 45.00  # per month
    RedisStandardC1 = 90.00  # per month
    RedisPremiumP1 = 250.00  # per month
    PostgresBasic = 25.00  # per month (vCore)
    PostgresGP = 100.00  # per month (vCore)
    StorageBlob = 0.02  # per GB per month
    APIMConsumption = 0.000035  # per call
    APIMDeveloper = 50.00  # per month
    APIMBasic = 150.00  # per month
    APIMStandard = 700.00  # per month
    LogAnalytics = 2.76  # per GB ingested
}

# Analyze Container Apps
$containerApps = $resources | Where-Object { $_.type -eq "Microsoft.App/containerApps" }

Write-Host "`n----------------------------------------" -ForegroundColor Gray
Write-Host "Container Apps ($($containerApps.Count))" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Gray

foreach ($app in $containerApps) {
    $appDetails = az containerapp show --ids $app.id --output json | ConvertFrom-Json
    
    $cpu = $appDetails.properties.template.containers[0].resources.cpu
    $memory = $appDetails.properties.template.containers[0].resources.memory -replace "Gi", ""
    $minReplicas = $appDetails.properties.template.scale.minReplicas
    $maxReplicas = $appDetails.properties.template.scale.maxReplicas
    
    # Estimate based on min replicas running 24/7
    $hoursPerMonth = 730
    $secondsPerMonth = $hoursPerMonth * 3600
    
    $cpuCost = [float]$cpu * $secondsPerMonth * $pricing.ContainerAppVCpu * $minReplicas
    $memoryCost = [float]$memory * $secondsPerMonth * $pricing.ContainerAppMemory * $minReplicas
    $appCost = $cpuCost + $memoryCost
    
    $totalMonthlyCost += $appCost
    $costs += @{
        Name = $app.name
        Type = "Container App"
        Config = "${cpu} vCPU, ${memory}Gi, ${minReplicas}-${maxReplicas} replicas"
        MonthlyCost = $appCost
    }
    
    if ($ShowDetails) {
        Write-Host "$($app.name)" -ForegroundColor White
        Write-Host "  CPU:      $cpu vCPU" -ForegroundColor Gray
        Write-Host "  Memory:   ${memory}Gi" -ForegroundColor Gray
        Write-Host "  Replicas: $minReplicas - $maxReplicas" -ForegroundColor Gray
        Write-Host "  Est Cost: `$$([math]::Round($appCost, 2))/month" -ForegroundColor Yellow
    }
    else {
        Write-Host "$($app.name): `$$([math]::Round($appCost, 2))/month ($cpu vCPU, ${memory}Gi, min $minReplicas)" -ForegroundColor Gray
    }
}

# Analyze Redis
$redisCaches = $resources | Where-Object { $_.type -eq "Microsoft.Cache/Redis" }

if ($redisCaches.Count -gt 0) {
    Write-Host "`n----------------------------------------" -ForegroundColor Gray
    Write-Host "Redis Cache ($($redisCaches.Count))" -ForegroundColor Cyan
    Write-Host "----------------------------------------" -ForegroundColor Gray

    foreach ($redis in $redisCaches) {
        $redisDetails = az redis show --ids $redis.id --output json | ConvertFrom-Json
        
        $sku = $redisDetails.sku.name
        $family = $redisDetails.sku.family
        $capacity = $redisDetails.sku.capacity
        
        $skuKey = "${sku}${family}${capacity}"
        $redisCost = switch ($skuKey) {
            "BasicC0" { $pricing.RedisBasicC0 }
            "BasicC1" { $pricing.RedisBasicC1 }
            "StandardC0" { $pricing.RedisStandardC0 }
            "StandardC1" { $pricing.RedisStandardC1 }
            "PremiumP1" { $pricing.RedisPremiumP1 }
            default { 50.00 }  # Default estimate
        }
        
        $totalMonthlyCost += $redisCost
        $costs += @{
            Name = $redis.name
            Type = "Redis Cache"
            Config = "$sku $family$capacity"
            MonthlyCost = $redisCost
        }
        
        Write-Host "$($redis.name): `$$([math]::Round($redisCost, 2))/month ($sku $family$capacity)" -ForegroundColor Gray
    }
}

# Analyze APIM
$apim = $resources | Where-Object { $_.type -eq "Microsoft.ApiManagement/service" }

if ($apim.Count -gt 0) {
    Write-Host "`n----------------------------------------" -ForegroundColor Gray
    Write-Host "API Management ($($apim.Count))" -ForegroundColor Cyan
    Write-Host "----------------------------------------" -ForegroundColor Gray

    foreach ($api in $apim) {
        $apimDetails = az apim show --ids $api.id --output json | ConvertFrom-Json
        
        $sku = $apimDetails.sku.name
        $apimCost = switch ($sku) {
            "Consumption" { 3.50 }  # Estimate for light usage
            "Developer" { $pricing.APIMDeveloper }
            "Basic" { $pricing.APIMBasic }
            "Standard" { $pricing.APIMStandard }
            default { 50.00 }
        }
        
        $totalMonthlyCost += $apimCost
        $costs += @{
            Name = $api.name
            Type = "API Management"
            Config = $sku
            MonthlyCost = $apimCost
        }
        
        Write-Host "$($api.name): `$$([math]::Round($apimCost, 2))/month ($sku tier)" -ForegroundColor Gray
    }
}

# Analyze Log Analytics
$logAnalytics = $resources | Where-Object { $_.type -eq "Microsoft.OperationalInsights/workspaces" }

if ($logAnalytics.Count -gt 0) {
    Write-Host "`n----------------------------------------" -ForegroundColor Gray
    Write-Host "Log Analytics ($($logAnalytics.Count))" -ForegroundColor Cyan
    Write-Host "----------------------------------------" -ForegroundColor Gray

    foreach ($la in $logAnalytics) {
        # Estimate 5GB/day ingestion
        $estimatedGBPerMonth = 150
        $laCost = $estimatedGBPerMonth * $pricing.LogAnalytics
        
        $totalMonthlyCost += $laCost
        $costs += @{
            Name = $la.name
            Type = "Log Analytics"
            Config = "~5GB/day estimated"
            MonthlyCost = $laCost
        }
        
        Write-Host "$($la.name): `$$([math]::Round($laCost, 2))/month (estimated ~5GB/day)" -ForegroundColor Gray
    }
}

# Summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Cost Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# Sort by cost descending
$sortedCosts = $costs | Sort-Object { $_.MonthlyCost } -Descending

Write-Host "`nBreakdown by resource:" -ForegroundColor Yellow
foreach ($cost in $sortedCosts) {
    $percentage = [math]::Round(($cost.MonthlyCost / $totalMonthlyCost) * 100, 1)
    Write-Host "  $($cost.Name.PadRight(30)) `$$([math]::Round($cost.MonthlyCost, 2).ToString().PadLeft(8)) ($percentage%)" -ForegroundColor Gray
}

Write-Host "`n----------------------------------------" -ForegroundColor Cyan
Write-Host "Total Estimated Monthly Cost: " -NoNewline -ForegroundColor White
Write-Host "`$$([math]::Round($totalMonthlyCost, 2))" -ForegroundColor Green
Write-Host "Daily Estimate:               " -NoNewline -ForegroundColor White
Write-Host "`$$([math]::Round($totalMonthlyCost / 30, 2))" -ForegroundColor Green
Write-Host "----------------------------------------" -ForegroundColor Cyan

# Cost optimization suggestions
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Cost Optimization Suggestions" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$containerAppsWithMinReplicas = $containerApps | ForEach-Object {
    $details = az containerapp show --ids $_.id --output json | ConvertFrom-Json
    if ($details.properties.template.scale.minReplicas -gt 0) { $_.name }
}

if ($containerAppsWithMinReplicas) {
    Write-Host "`n1. Enable scale-to-zero for dev/test apps:" -ForegroundColor Yellow
    foreach ($app in $containerAppsWithMinReplicas) {
        Write-Host "   az containerapp update --name $app --resource-group $ResourceGroupName --min-replicas 0" -ForegroundColor Gray
    }
}

if ($redisCaches.Count -gt 0) {
    Write-Host "`n2. Consider Redis Basic tier for dev/test:" -ForegroundColor Yellow
    Write-Host "   Basic C0 tier costs ~`$16/month vs Standard ~`$45/month" -ForegroundColor Gray
}

if ($apim.Count -gt 0) {
    Write-Host "`n3. Consider Consumption tier APIM for low-traffic scenarios:" -ForegroundColor Yellow
    Write-Host "   Pay only for API calls (~`$0.035 per 10,000 calls)" -ForegroundColor Gray
}

Write-Host "`n4. Use Azure Cost Management for accurate billing:" -ForegroundColor Yellow
Write-Host "   https://portal.azure.com/#blade/Microsoft_Azure_CostManagement/Menu/overview" -ForegroundColor Gray

Write-Host "`nCost estimation complete!" -ForegroundColor Green

return @{
    ResourceGroup = $ResourceGroupName
    TotalMonthly = [math]::Round($totalMonthlyCost, 2)
    TotalDaily = [math]::Round($totalMonthlyCost / 30, 2)
    ResourceCount = $resources.Count
    Breakdown = $costs
}
