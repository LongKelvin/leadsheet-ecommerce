#!/bin/bash
# Full Docker Development Script
# Starts ALL services in Docker (infrastructure + applications)
# Use this for production-like testing

echo "🐳 Starting ALL Services in Docker..."
echo "   - All Infrastructure Services"
echo "   - API Gateway (localhost:8000)"
echo "   - UserService (via gateway)"
echo "   - FileStorageService (via gateway)"
echo ""

# Use .env.docker for full Docker deployment
if [ ! -f "../.env.docker" ]; then
    echo "❌ .env.docker not found. Please ensure it exists for proper configuration."
    exit 1
fi

echo "✅ Using .env.docker for configuration"

# Start all services
docker-compose -f ../docker-compose.yaml --env-file ../.env.docker up --build

echo ""
echo "🌐 Access Points:"
echo "   - API Gateway: http://localhost:8000"
echo "   - Users API: http://localhost:8000/users/"
echo "   - Files API: http://localhost:8000/files/"
echo "   - pgAdmin: http://localhost:5050"
echo "   - RabbitMQ Management: http://localhost:15672"
echo "   - MinIO Console: http://localhost:9001"
