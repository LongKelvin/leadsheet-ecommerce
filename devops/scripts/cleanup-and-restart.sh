#!/bin/bash
# Complete Docker cleanup and restart script for WSL

set -e  # exit on first error

echo "🧹 Cleaning up Docker environment..."
echo ""

# Ensure LF endings (skip if fix-line-endings.sh is missing)
if [ -f ./fix-line-endings.sh ]; then
  echo "🔧 Fixing line endings for WSL compatibility..."
  dos2unix ./fix-line-endings.sh >/dev/null 2>&1 || true
  ./fix-line-endings.sh
  echo ""
fi

# Stop and remove containers
echo "🛑 Stopping all containers..."
docker compose down --remove-orphans 2>/dev/null || echo "No containers to stop"

echo "🗑️ Removing all unused containers..."
docker container prune -f

# Remove dangling images, volumes, networks
echo "🧽 Cleaning up Docker resources..."
docker image prune -f
docker volume prune -f
docker network prune -f

# Remove project-specific volumes if they exist
echo "📦 Removing project-specific volumes..."
for vol in leadsheet-postgres-data leadsheet-pgadmin-data redis-data minio-data; do
  docker volume rm "$vol" 2>/dev/null || echo "Volume $vol not found"
done

echo ""
echo "✅ Docker cleanup complete!"
echo ""

# Generate fresh pgAdmin configuration (if script exists)
if [ -f ./setup-pgadmin-enhanced.sh ]; then
  echo "🔧 Setting up enhanced pgAdmin configuration..."
  dos2unix ./setup-pgadmin-enhanced.sh >/dev/null 2>&1 || true
  ./setup-pgadmin-enhanced.sh
  echo ""
fi

# Start infrastructure services
echo "🚀 Starting infrastructure services..."
docker compose -f ../docker-compose.infrastructure.yaml --env-file ../.env.local up -d

echo ""
echo "⏳ Waiting for services to be ready..."
sleep 10

echo ""
echo "📊 Service status:"
docker compose -f ../docker-compose.infrastructure.yaml ps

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
