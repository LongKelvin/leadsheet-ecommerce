#!/bin/bash
# Infrastructure-Only Development Script
# Starts PostgreSQL, Redis, RabbitMQ, MinIO in Docker
# Use this when you want to run UserService and FileStorageService locally for debugging

echo "🚀 Starting Infrastructure Services in Docker..."
echo "   - PostgreSQL (localhost:5432)"
echo "   - Redis (localhost:6379)"
echo "   - RabbitMQ (localhost:5672, Management: localhost:15672)"
echo "   - MinIO (localhost:9000, Console: localhost:9001)"
echo "   - pgAdmin (localhost:5050)"
echo ""

# Use .env.local for infrastructure (localhost connections)
if [ ! -f "../.env.local" ]; then
    echo "❌ .env.local not found. Please ensure it exists for proper configuration."
    exit 1
fi

echo "✅ Using .env.local for configuration"

# Setup pgAdmin with auto-configuration
echo "🔧 Setting up pgAdmin auto-configuration..."
./setup-pgadmin-enhanced.sh
echo ""

# Start infrastructure services
docker-compose -f ../docker-compose.infrastructure.yaml --env-file ../.env.local up -d

echo ""
echo "✅ Infrastructure services starting..."
echo ""
echo "🔧 Next Steps:"
echo "   1. Wait for services to be healthy (check Docker Desktop)"
echo "   2. Start UserService locally:"
echo "      cd src/backend/UserService/UserService.Api"
echo "      dotnet run --urls 'http://localhost:5000'"
echo ""
echo "   3. Start FileStorageService locally:"
echo "      cd src/backend/FileStorageService/FileStorageService.Api"
echo "      dotnet run --urls 'http://localhost:5100'"
echo ""
echo "🌐 Service URLs:"
echo "   - UserService: http://localhost:5000"
echo "   - FileStorageService: http://localhost:5100"
echo "   - PostgreSQL: localhost:5432"
echo "   - pgAdmin: http://localhost:5050"
echo "   - RabbitMQ Management: http://localhost:15672"
echo "   - MinIO Console: http://localhost:9001"
