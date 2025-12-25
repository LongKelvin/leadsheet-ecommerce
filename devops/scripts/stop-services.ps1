# Stop all Docker services
Write-Host "🛑 Stopping Docker Services..." -ForegroundColor Red

# Stop full Docker deployment
Write-Host "Stopping full deployment..." -ForegroundColor Yellow
docker-compose -f ../docker-compose.yaml down

# Stop infrastructure-only deployment  
Write-Host "Stopping infrastructure services..." -ForegroundColor Yellow
docker-compose -f ../docker-compose.infrastructure.yaml down

# Clean up (optional - uncomment if you want to remove volumes)
# Write-Host "Cleaning up volumes..." -ForegroundColor Yellow
# docker-compose -f ../docker-compose.yaml down -v
# docker-compose -f ../docker-compose.infrastructure.yaml down -v

Write-Host "✅ All services stopped" -ForegroundColor Green
