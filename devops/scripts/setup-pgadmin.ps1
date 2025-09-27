# Script to generate pgAdmin servers.json with environment variables

# Create pgadmin directory if it doesn't exist
if (!(Test-Path -Path "./pgadmin")) {
    New-Item -ItemType Directory -Path "./pgadmin" -Force
}

# Read environment variables from .env.local (for infrastructure mode)
$envFile = if (Test-Path "../.env.local") { "../.env.local" } else { "../.env.docker" }

if (Test-Path $envFile) {
    Get-Content $envFile | ForEach-Object {
        if ($_ -match "^([^#][^=]+)=(.*)$") {
            [Environment]::SetEnvironmentVariable($matches[1], $matches[2], [EnvironmentVariableTarget]::Process)
        }
    }
    Write-Host "📄 Using configuration from: $envFile" -ForegroundColor Cyan
} else {
    Write-Host "⚠️ No environment file found, using defaults" -ForegroundColor Yellow
}

# Get environment variables with defaults
# For pgAdmin (running in Docker), it needs to connect to the service name, not localhost
$postgresHost = "leadsheet-db"  # Always use service name for Docker-to-Docker communication
$postgresPort = if ($env:POSTGRES_PORT) { $env:POSTGRES_PORT } else { "5432" }
$maintenanceDb = "postgres"  # Always connect to default postgres database first
$postgresUser = if ($env:POSTGRES_USER) { $env:POSTGRES_USER } else { "postgres" }

# Generate servers.json with actual environment values
$serversConfig = @"
{
    "Servers": {
        "1": {
            "Name": "LeadSheet Server",
            "Group": "Servers",
            "Host": "$postgresHost",
            "Port": $postgresPort,
            "MaintenanceDB": "$maintenanceDb",
            "Username": "$postgresUser",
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
"@

$serversConfig | Out-File -FilePath "./pgadmin/servers.json" -Encoding UTF8

Write-Host "✅ Generated pgAdmin servers.json with environment variables" -ForegroundColor Green
Write-Host "   Host: $postgresHost" -ForegroundColor Cyan
Write-Host "   Port: $postgresPort" -ForegroundColor Cyan
Write-Host "   Database: $userDbName" -ForegroundColor Cyan
Write-Host "   Username: $postgresUser" -ForegroundColor Cyan
