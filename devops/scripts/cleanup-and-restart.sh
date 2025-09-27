#!/bin/bash
# Complete Docker cleanup and restart script for WSL

echo "🧹 Cleaning up Docker environment..."
echo ""

# Fix Windows line endings first
echo "🔧 Fixing line endings for WSL compatibility..."
./fix-line-endings.sh
echo ""

# Stop all running containers
echo "🛑 Stopping all containers..."
docker-compose down --remove-orphans 2>/dev/null || echo "No containers to stop"

# Remove all containers for this project
echo "🗑️ Removing all project containers..."
docker container prune -f

# Remove dangling images and volumes
echo "🧽 Cleaning up Docker resources..."
docker image prune -f
docker volume prune -f
docker network prune -f

# Remove specific volumes if they exist
echo "📦 Removing project-specific volumes..."
docker volume rm leadsheet-postgres-data 2>/dev/null || echo "postgres volume not found"
docker volume rm leadsheet-pgadmin-data 2>/dev/null || echo "pgadmin volume not found"
docker volume rm redis-data 2>/dev/null || echo "redis volume not found"
docker volume rm minio-data 2>/dev/null || echo "minio volume not found"

echo ""
echo "✅ Docker cleanup complete!"
echo ""

# Generate fresh pgAdmin configuration
echo "🔧 Setting up enhanced pgAdmin configuration..."
./setup-pgadmin-enhanced.sh

echo ""
echo "🚀 Starting infrastructure services..."
docker-compose -f ../docker-compose.infrastructure.yaml --env-file ../.env.local up -d

echo ""
echo "⏳ Waiting for services to be ready..."
sleep 10

echo ""
echo "📊 Service status:"
docker-compose -f ../docker-compose.infrastructure.yaml ps

echo ""
echo "🌐 Service URLs:"
echo "   - PostgreSQL: localhost:5432"
echo "   - pgAdmin: http://localhost:5050"
echo "   - RabbitMQ Management: http://localhost:15672"
echo "   - MinIO Console: http://localhost:9001"
echo "   - Redis: localhost:6379"
echo ""
echo "💡 pgAdmin Manual Setup (One-time only):"
echo "   1. Open: http://localhost:5050"
echo "   2. Login: admin@leadsheet.com / admin@123"
echo "   3. Right-click 'Servers' → Create → Server"
echo "   4. General Tab → Name: 'LeadSheet Server'"
echo "   5. Connection Tab:"
echo "      - Host: leadsheet-db"
echo "      - Port: 5432"
echo "      - Database: postgres"
echo "      - Username: postgres"
echo "      - Password: admin@123"
echo "   6. Save & Connect!"
echo ""
echo "📚 You'll then see these databases:"
echo "   - postgres (system)"
echo "   - UsersDB (after UserService runs)"
echo "   - FileStorageDB (after FileStorageService runs)"
