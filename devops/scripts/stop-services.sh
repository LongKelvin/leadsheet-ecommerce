#!/bin/bash
# Service Shutdown Script
# Stops all running Docker services and cleans up

echo "🛑 Stopping ALL Services..."
echo ""

# Function to stop Docker services safely
stop_docker_services() {
    echo "📦 Stopping Docker Services..."
    
    # Stop all services from both compose files
    docker-compose -f ../docker-compose.yaml down
    docker-compose -f ../docker-compose.infrastructure.yaml down
    
    echo "✅ Docker services stopped"
}

# Function to clean up Docker resources (optional)
cleanup_docker() {
    read -p "🧹 Clean up unused Docker resources? (y/N): " cleanup
    if [[ $cleanup =~ ^[Yy]$ ]]; then
        echo "🧹 Cleaning up Docker resources..."
        docker system prune -f
        echo "✅ Docker cleanup complete"
    fi
}

# Main execution
stop_docker_services

# Optional cleanup
echo ""
cleanup_docker

echo ""
echo "🏁 All services stopped successfully!"
echo ""
echo "💡 Tip: To start services again:"
echo "   - Infrastructure only: ./start-infrastructure.sh"
echo "   - Full Docker setup: ./start-docker.sh"
