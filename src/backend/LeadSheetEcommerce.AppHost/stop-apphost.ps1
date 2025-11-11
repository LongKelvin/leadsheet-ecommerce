# LeadSheetEcommerce AppHost - Stop Script
# Gracefully stops all running containers and services

param(
    [switch]$RemoveVolumes,
    [switch]$Force
)

$ErrorActionPreference = "Stop"

Write-Host "╔══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  LeadSheetEcommerce - Stop AppHost                      ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Stop Docker containers created by Aspire
Write-Host "Stopping Docker containers..." -ForegroundColor Yellow

$containers = @(
    "leadsheet-postgres",
    "leadsheet-redis",
    "leadsheet-rabbitmq",
    "leadsheet-elasticsearch",
    "leadsheet-minio"
)

foreach ($container in $containers) {
    try {
        $exists = docker ps -a --filter "name=$container" --format "{{.Names}}"
        
        if ($exists) {
            Write-Host "Stopping $container..." -ForegroundColor Gray
            
            if ($Force) {
                docker kill $container 2>$null
            } else {
                docker stop $container 2>$null
            }
            
            Write-Host "✓ Stopped $container" -ForegroundColor Green
        }
    } catch {
        Write-Host "⚠ Could not stop $container" -ForegroundColor Yellow
    }
}

# Remove volumes if requested
if ($RemoveVolumes) {
    Write-Host ""
    Write-Host "Removing volumes..." -ForegroundColor Yellow
    
    $volumes = @(
        "leadsheet-postgres-data",
        "leadsheet-redis-data",
        "leadsheet-rabbitmq-data",
        "leadsheet-elasticsearch-data",
        "leadsheet-minio-data"
    )
    
    foreach ($volume in $volumes) {
        try {
            $exists = docker volume ls --filter "name=$volume" --format "{{.Name}}"
            
            if ($exists) {
                Write-Host "Removing $volume..." -ForegroundColor Gray
                docker volume rm $volume 2>$null
                Write-Host "✓ Removed $volume" -ForegroundColor Green
            }
        } catch {
            Write-Host "⚠ Could not remove $volume" -ForegroundColor Yellow
        }
    }
}

Write-Host ""
Write-Host "✓ AppHost stopped successfully" -ForegroundColor Green
Write-Host ""

if (!$RemoveVolumes) {
    Write-Host "Note: Data volumes were preserved. Use -RemoveVolumes to clean up." -ForegroundColor Gray
}
