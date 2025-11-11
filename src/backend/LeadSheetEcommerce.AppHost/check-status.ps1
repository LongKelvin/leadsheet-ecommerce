# LeadSheetEcommerce AppHost - Status Script
# Shows the status of all services and infrastructure

$ErrorActionPreference = "Stop"

Write-Host "╔══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║  LeadSheetEcommerce - AppHost Status                    ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check Docker containers
Write-Host "Infrastructure Status:" -ForegroundColor Yellow
Write-Host ""

$containers = @(
    @{ Name = "leadsheet-postgres"; Port = "5432" },
    @{ Name = "leadsheet-redis"; Port = "6379" },
    @{ Name = "leadsheet-rabbitmq"; Port = "5672/15672" },
    @{ Name = "leadsheet-elasticsearch"; Port = "9200" },
    @{ Name = "leadsheet-minio"; Port = "9000/9001" }
)

foreach ($container in $containers) {
    $status = docker ps --filter "name=$($container.Name)" --format "{{.Status}}"
    
    if ($status) {
        Write-Host "✓ $($container.Name)" -ForegroundColor Green -NoNewline
        Write-Host " - Port: $($container.Port)" -ForegroundColor Gray
    } else {
        Write-Host "✗ $($container.Name)" -ForegroundColor Red -NoNewline
        Write-Host " - Not running" -ForegroundColor Gray
    }
}

Write-Host ""

# Check service endpoints
Write-Host "Service Endpoints:" -ForegroundColor Yellow
Write-Host ""

$endpoints = @(
    @{ Name = "Aspire Dashboard"; Url = "http://localhost:18888" },
    @{ Name = "API Gateway"; Url = "http://localhost:5041/health" },
    @{ Name = "UserService"; Url = "http://localhost:5134/health" },
    @{ Name = "LeadService"; Url = "http://localhost:5085/health" },
    @{ Name = "OrderService"; Url = "http://localhost:5094/health" },
    @{ Name = "PaymentService"; Url = "http://localhost:5141/health" },
    @{ Name = "FileStorageService"; Url = "http://localhost:5240/health" }
)

foreach ($endpoint in $endpoints) {
    try {
        $response = Invoke-WebRequest -Uri $endpoint.Url -Method GET -TimeoutSec 2 -UseBasicParsing
        
        if ($response.StatusCode -eq 200) {
            Write-Host "✓ $($endpoint.Name)" -ForegroundColor Green -NoNewline
            Write-Host " - $($endpoint.Url)" -ForegroundColor Gray
        } else {
            Write-Host "⚠ $($endpoint.Name)" -ForegroundColor Yellow -NoNewline
            Write-Host " - Status: $($response.StatusCode)" -ForegroundColor Gray
        }
    } catch {
        Write-Host "✗ $($endpoint.Name)" -ForegroundColor Red -NoNewline
        Write-Host " - Not responding" -ForegroundColor Gray
    }
}

Write-Host ""

# Show volumes
Write-Host "Data Volumes:" -ForegroundColor Yellow
Write-Host ""

$volumes = docker volume ls --filter "name=leadsheet-" --format "{{.Name}}"

if ($volumes) {
    foreach ($volume in $volumes) {
        Write-Host "✓ $volume" -ForegroundColor Green
    }
} else {
    Write-Host "No volumes found" -ForegroundColor Gray
}

Write-Host ""
