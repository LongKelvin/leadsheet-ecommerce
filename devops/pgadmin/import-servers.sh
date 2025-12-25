#!/bin/bash
# pgAdmin Server Import Script
# This script runs inside the pgAdmin container to import server configuration

# Wait for pgAdmin to be ready
sleep 5

# Import servers.json if it exists
if [ -f "/pgadmin4/servers.json" ]; then
    echo "Importing pgAdmin server configuration..."
    
    # Use pgAdmin's import functionality
    python /pgadmin4/setup.py --load-servers /pgadmin4/servers.json --user admin@leadsheet.com
    
    echo "Server configuration imported successfully"
else
    echo "No servers.json found for import"
fi
