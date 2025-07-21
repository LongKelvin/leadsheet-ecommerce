#!/bin/bash
# Environment Detection Test Script
# Validates environment setup and configuration

echo "🔍 Environment Detection Test"
echo "=========================="

# Check current directory
echo "📍 Current Directory: $(pwd)"
echo ""

# Test environment file detection
echo "📄 Environment Files Check:"
echo ""

# Check for .env files in parent directory
if [ -f "../.env.local" ]; then
    echo "✅ .env.local found"
else
    echo "❌ .env.local not found"
fi

if [ -f "../.env.docker" ]; then
    echo "✅ .env.docker found"
else
    echo "❌ .env.docker not found"
fi

echo ""

# Test Docker availability
echo "🐳 Docker Environment Check:"
echo ""

if command -v docker &> /dev/null; then
    echo "✅ Docker CLI available"
    
    if docker info &> /dev/null; then
        echo "✅ Docker daemon running"
        echo "   Version: $(docker --version)"
    else
        echo "❌ Docker daemon not running"
    fi
else
    echo "❌ Docker CLI not available"
fi

echo ""

if command -v docker-compose &> /dev/null; then
    echo "✅ Docker Compose available"
    echo "   Version: $(docker-compose --version)"
else
    echo "❌ Docker Compose not available"
fi

echo ""

# Test .NET availability for local development
echo "⚙️ .NET Environment Check:"
echo ""

if command -v dotnet &> /dev/null; then
    echo "✅ .NET CLI available"
    echo "   Version: $(dotnet --version)"
else
    echo "❌ .NET CLI not available"
fi

echo ""

# Check Docker Compose files
echo "📋 Docker Compose Files Check:"
echo ""

if [ -f "../docker-compose.yaml" ]; then
    echo "✅ docker-compose.yaml found"
else
    echo "❌ docker-compose.yaml not found"
fi

if [ -f "../docker-compose.infrastructure.yaml" ]; then
    echo "✅ docker-compose.infrastructure.yaml found"
else
    echo "❌ docker-compose.infrastructure.yaml not found"
fi

echo ""

# Check for common ports
echo "🌐 Port Availability Check:"
echo ""

ports=(5432 5672 15672 9000 9001 6379 8000 5001 5002)
port_names=("PostgreSQL" "RabbitMQ" "RabbitMQ Management" "MinIO API" "MinIO Console" "Redis" "API Gateway" "UserService" "FileStorageService")

for i in "${!ports[@]}"; do
    port=${ports[$i]}
    name=${port_names[$i]}
    
    if lsof -i :$port &> /dev/null 2>&1 || netstat -tuln 2>/dev/null | grep -q ":$port "; then
        echo "⚠️  Port $port ($name) is in use"
    else
        echo "✅ Port $port ($name) is available"
    fi
done

echo ""
echo "🎯 Recommended Development Mode:"

# Simple environment detection based on available tools
if command -v dotnet &> /dev/null && command -v docker &> /dev/null; then
    echo "   💡 HYBRID MODE - Use ./start-infrastructure.sh + run services locally"
elif command -v docker &> /dev/null; then
    echo "   💡 DOCKER MODE - Use ./start-docker.sh for full containerization"
else
    echo "   ⚠️ Missing dependencies - Please install Docker and/or .NET"
fi

echo ""
echo "🏁 Environment test complete!"
