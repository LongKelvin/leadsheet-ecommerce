# Full Docker Development Script
# Starts ALL services in Docker (infrastructure + applications)
# Use this for production-like testing

Write-Host "🐳 Starting ALL Services in Docker..." -ForegroundColor Cyan
Write-Host "   - All Infrastructure Services" -ForegroundColor Yellow
Write-Host "   - API Gateway (localhost:8000)" -ForegroundColor Yellow
Write-Host "   - UserService (via gateway)" -ForegroundColor Yellow
Write-Host "   - FileStorageService (via gateway)" -ForegroundColor Yellow
Write-Host ""

# Use .env.docker for full Docker deployment
if (-not (Test-Path "../.env.docker")) {
    Write-Host "❌ .env.docker not found. Please ensure it exists for proper configuration." -ForegroundColor Red
    exit 1
}

Write-Host "✅ Using .env.docker for configuration" -ForegroundColor Green

# Start all services
docker-compose -f ../docker-compose.yaml --env-file ../.env.docker up --build

Write-Host ""
Write-Host "🌐 Access Points:" -ForegroundColor Cyan
Write-Host "   - API Gateway: http://localhost:8000" -ForegroundColor White
Write-Host "   - Users API: http://localhost:8000/users/" -ForegroundColor White
Write-Host "   - Files API: http://localhost:8000/files/" -ForegroundColor White
Write-Host "   - pgAdmin: http://localhost:5050" -ForegroundColor White
Write-Host "   - RabbitMQ Management: http://localhost:15672" -ForegroundColor White
Write-Host "   - MinIO Console: http://localhost:9001" -ForegroundColor White
