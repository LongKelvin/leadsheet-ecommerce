#!/bin/bash
# Enhanced pgAdmin Setup Script
# Creates proper server configuration for auto-import

# Create pgadmin directory if it doesn't exist
mkdir -p ./pgadmin

# Read environment variables from .env.local (for infrastructure mode) or .env.docker
if [ -f "../.env.local" ]; then
    # Convert Windows line endings to Unix and source the file
    sed 's/\r$//' ../.env.local > /tmp/.env.local.unix
    source /tmp/.env.local.unix
    rm -f /tmp/.env.local.unix
    echo "📄 Using configuration from: .env.local"
elif [ -f "../.env.docker" ]; then
    # Convert Windows line endings to Unix and source the file
    sed 's/\r$//' ../.env.docker > /tmp/.env.docker.unix
    source /tmp/.env.docker.unix
    rm -f /tmp/.env.docker.unix
    echo "📄 Using configuration from: .env.docker"
else
    echo "⚠️ No environment file found, using defaults"
    USER_DB_NAME="UsersDB"
    FILE_DB_NAME="FileStorageDB"
fi

# Create servers.json for pgAdmin auto-import
cat > ./pgadmin/servers.json << 'EOF'
{
    "Servers": {
        "1": {
            "Name": "LeadSheet Server",
            "Group": "Servers",
            "Host": "leadsheet-db",
            "Port": 5432,
            "MaintenanceDB": "postgres",
            "Username": "postgres",
            "SSLMode": "prefer",
            "SSLCompression": 0,
            "Timeout": 10,
            "UseSSHTunnel": 0,
            "TunnelHost": "",
            "TunnelPort": "22",
            "TunnelUsername": "",
            "TunnelAuthentication": 0,
            "Shared": false,
            "BGColor": "",
            "FGColor": "",
            "Service": "",
            "PassFile": "",
            "Comment": "Auto-configured LeadSheet PostgreSQL Server"
        }
    }
}
EOF

# Create pgpassfile for automatic password handling
cat > ./pgadmin/pgpassfile << EOF
leadsheet-db:5432:*:${POSTGRES_USER:-postgres}:${POSTGRES_PASSWORD:-admin@123}
EOF

# Set proper permissions for pgpassfile
chmod 600 ./pgadmin/pgpassfile 2>/dev/null || true

echo "✅ Generated pgAdmin configuration files"
echo "   Server Name: LeadSheet Server"
echo "   Host: leadsheet-db"
echo "   Port: 5432"
echo "   MaintenanceDB: postgres"
echo "   Username: ${POSTGRES_USER:-postgres}"
echo ""
echo "📚 Available Databases After Services Start:"
echo "   - postgres (default PostgreSQL database)"
echo "   - ${USER_DB_NAME} (Users microservice)"
echo "   - ${FILE_DB_NAME} (Files microservice)"
echo ""
echo "🔐 Password will be auto-filled from pgpassfile"
echo ""
echo "📖 Manual Setup Guide: ./pgadmin/connection-guide.md"
