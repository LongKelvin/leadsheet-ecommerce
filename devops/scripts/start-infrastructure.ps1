# Infrastructure-Only Development Script
# Starts PostgreSQL, Redis, RabbitMQ, MinIO in Docker
# Use this when you want to run UserService and FileStorageService locally for debugging

Write-Host "🚀 Starting Infrastructure Services in Docker..." -ForegroundColor Cyan
Write-Host "   - PostgreSQL (localhost:5432)" -ForegroundColor Yellow
Write-Host "   - Redis (localhost:6379)" -ForegroundColor Yellow  
Write-Host "   - RabbitMQ (localhost:5672, Management: localhost:15672)" -ForegroundColor Yellow
Write-Host "   - MinIO (localhost:9000, Console: localhost:9001)" -ForegroundColor Yellow
Write-Host "   - pgAdmin (localhost:5050)" -ForegroundColor Yellow
Write-Host ""

# Use .env.local for infrastructure (localhost connections)
if (-not (Test-Path "../.env.local")) {
    Write-Host "❌ .env.local not found. Please ensure it exists for proper configuration." -ForegroundColor Red
    exit 1
}

Write-Host "✅ Using .env.local for configuration" -ForegroundColor Green

# Setup pgAdmin with auto-configuration
Write-Host "🔧 Setting up pgAdmin auto-configuration..." -ForegroundColor Yellow
& ".\setup-pgadmin.ps1"
Write-Host ""

# Start infrastructure services
docker-compose -f ../docker-compose.infrastructure.yaml --env-file ../.env.local up -d

Write-Host ""
Write-Host "✅ Infrastructure services starting..." -ForegroundColor Green
Write-Host ""
Write-Host "🔧 Next Steps:" -ForegroundColor Cyan
Write-Host "   1. Wait for services to be healthy (check Docker Desktop)" -ForegroundColor White
Write-Host "   2. Start UserService locally:" -ForegroundColor White
Write-Host "      cd src/backend/UserService/UserService.Api" -ForegroundColor Gray
Write-Host "      dotnet run --urls 'http://localhost:5000'" -ForegroundColor Gray
Write-Host ""
Write-Host "   3. Start FileStorageService locally:" -ForegroundColor White
Write-Host "      cd src/backend/FileStorageService/FileStorageService.Api" -ForegroundColor Gray
Write-Host "      dotnet run --urls 'http://localhost:5100'" -ForegroundColor Gray
Write-Host ""
Write-Host "🌐 Service URLs:" -ForegroundColor Cyan
Write-Host "   - UserService: http://localhost:5000" -ForegroundColor White
Write-Host "   - FileStorageService: http://localhost:5100" -ForegroundColor White
Write-Host "   - PostgreSQL: localhost:5432" -ForegroundColor White
Write-Host "   - pgAdmin: http://localhost:5050" -ForegroundColor White
Write-Host "   - RabbitMQ Management: http://localhost:15672" -ForegroundColor White
Write-Host "   - MinIO Console: http://localhost:9001" -ForegroundColor White
