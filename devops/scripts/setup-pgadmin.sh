#!/bin/bash
# Script to generate pgAdmin servers.json with environment variables

# Create pgadmin directory if it doesn't exist
mkdir -p ./pgadmin

# Read environment variables from .env.local (for infrastructure mode) or .env.docker
if [ -f "../.env.local" ]; then
    # Convert Windows line endings to Unix and export variables
    sed 's/\r$//' ../.env.local > /tmp/.env.local.unix
    export $(grep -v '^#' /tmp/.env.local.unix | xargs)
    rm -f /tmp/.env.local.unix
    echo "📄 Using configuration from: .env.local"
elif [ -f "../.env.docker" ]; then
    # Convert Windows line endings to Unix and export variables
    sed 's/\r$//' ../.env.docker > /tmp/.env.docker.unix
    export $(grep -v '^#' /tmp/.env.docker.unix | xargs)
    rm -f /tmp/.env.docker.unix
    echo "📄 Using configuration from: .env.docker"
else
    echo "⚠️ No environment file found, using defaults"
fi

# Generate servers.json with actual environment values
cat > ./pgadmin/servers.json << EOF
{
    "Servers": {
        "1": {
            "Name": "LeadSheet Server",
            "Group": "Servers",
            "Host": "leadsheet-db",
            "Port": ${POSTGRES_PORT:-5432},
            "MaintenanceDB": "postgres",
            "Username": "${POSTGRES_USER:-postgres}",
            "SSLMode": "prefer",
            "SSLCert": "<STORAGE_DIR>/.postgresql/postgresql.crt",
            "SSLKey": "<STORAGE_DIR>/.postgresql/postgresql.key",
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
            "Comment": "Auto-configured LeadSheet Database"
        }
    }
}
EOF

echo "✅ Generated pgAdmin servers.json with environment variables"
echo "   Server Name: LeadSheet Server"
echo "   Host: leadsheet-db"
echo "   Port: ${POSTGRES_PORT:-5432}"
echo "   MaintenanceDB: postgres"
echo "   Username: ${POSTGRES_USER:-postgres}"
echo ""
echo "📚 Available Databases:"
echo "   - postgres (default/maintenance)"
echo "   - ${USER_DB_NAME:-UsersDB} (Users microservice)"
echo "   - ${FILE_DB_NAME:-FileStorageDB} (Files microservice)"
