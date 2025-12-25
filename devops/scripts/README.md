# Local Service Runner Scripts

This directory contains scripts to help you run .NET microservices locally for development and debugging.

## Available Scripts

### 1. PowerShell Script (Recommended for Windows)
```powershell
# From devops directory
.\scripts\run-services-local.ps1 <profiles>
```

### 2. Bash Script (Linux/macOS/WSL)
```bash
# From devops directory
./scripts/run-services-local.sh <profiles>
```

### 3. Batch Script (Windows CMD)
```cmd
# From devops directory
scripts\run-services-local.bat <profiles>
```

## Available Profiles

| Profile | Service | Port | URL |
|---------|---------|------|-----|
| `gateway` | API Gateway | 5041 | https://localhost:5041 |
| `user` | User Service | 5134 | https://localhost:5134 |
| `filestorage` | File Storage Service | 5240 | https://localhost:5240 |
| `payment` | Payment Service | 5085 | https://localhost:5085 |
| `order` | Order Service | 5141 | https://localhost:5141 |
| `lead` | Lead Service | 5094 | https://localhost:5094 |
| `all` | All Services | - | All URLs above |

## Usage Examples

### Debug File Storage Service
Run File Storage Service with its dependencies:
```powershell
# PowerShell
.\scripts\run-services-local.ps1 filestorage user gateway

# Bash
./scripts/run-services-local.sh filestorage user gateway

# Batch
scripts\run-services-local.bat filestorage user gateway
```

### Run Gateway and User Service Only
```powershell
# PowerShell
.\scripts\run-services-local.ps1 gateway user

# Bash
./scripts/run-services-local.sh gateway user

# Batch
scripts\run-services-local.bat gateway user
```

### Run All Services
```powershell
# PowerShell
.\scripts\run-services-local.ps1 all

# Bash
./scripts/run-services-local.sh all

# Batch
scripts\run-services-local.bat all
```

## How It Works

1. **Validation**: Scripts validate that all requested service projects exist
2. **Confirmation**: Shows what services will be started and asks for confirmation
3. **New Windows**: Each service runs in its own terminal/command window
4. **Port Alignment**: Uses the same ports as defined in `launchSettings.json`

## Features

- ✅ **Profile-based**: Start only the services you need
- ✅ **Cross-platform**: PowerShell, Bash, and Batch versions
- ✅ **Separate windows**: Each service in its own terminal for easy debugging
- ✅ **Port consistency**: Aligned with launchSettings.json and service constants
- ✅ **Error handling**: Validates projects exist before starting
- ✅ **User-friendly**: Colored output and clear instructions

## Development Workflow

### For File Storage Service Development
```powershell
# Start dependencies needed for file storage debugging
.\scripts\run-services-local.ps1 filestorage user gateway
```

This will start:
- File Storage Service (your debug target)
- User Service (for authentication)
- API Gateway (for routing)

### For Full Integration Testing
```powershell
# Start all services
.\scripts\run-services-local.ps1 all
```

### For Specific Service Testing
```powershell
# Start just what you need
.\scripts\run-services-local.ps1 payment order
```

## Stopping Services

- **Close terminal windows** to stop individual services
- **Use Ctrl+C** in each terminal window for graceful shutdown
- Services will stop automatically when their terminal windows are closed

## Troubleshooting

### Common Issues

1. **Project not found**: Ensure you're running the script from the `devops` directory
2. **Port conflicts**: Check if ports are already in use by other applications
3. **Permission errors**: Make sure scripts have execute permissions (Linux/macOS)

### Making Scripts Executable (Linux/macOS)
```bash
chmod +x scripts/run-services-local.sh
```

### PowerShell Execution Policy (Windows)
If you get execution policy errors:
```powershell
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

## Integration with Development

These scripts work perfectly with:
- **Visual Studio/VS Code debugging**: Start dependencies, then debug your target service
- **Service discovery**: All services use the correct ports for inter-service communication
- **Environment variables**: Services can communicate using the URLs defined in constants
- **Docker development**: Use these for local development, Docker for integration testing

## Related Files

- `ServiceNames.cs` - Service name constants used by all services
- `docker-compose.yaml` - Docker version for containerized development
- `.env-example` - Environment variables for service URLs
