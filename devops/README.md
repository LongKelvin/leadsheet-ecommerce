# DevOps - LeadSheet E-commerce

This directory contains all DevOps-related files for deployment, CI/CD, and development automation.

## 📁 Directory Structure

```
devops/
├── .github/
│   └── workflows/
│       └── ci-cd.yml           # GitHub Actions CI/CD pipeline
├── scripts/                    # Development & deployment scripts
│   ├── deploy.sh              # Production deployment script
│   ├── setup-db.sql           # Database initialization
│   ├── start-docker.ps1       # Start all services in Docker
│   ├── start-infrastructure.ps1 # Start infrastructure only
│   ├── stop-services.ps1      # Stop all Docker services
│   └── test-env.ps1           # Test environment detection
├── docker-compose.yml         # Legacy Docker compose file
└── README.md                  # This file
```

## 🚀 Development Scripts

### PowerShell Scripts (Windows)

#### `start-infrastructure.ps1`
Starts only the infrastructure services in Docker for hybrid development:
- PostgreSQL (database)
- Redis (cache)
- RabbitMQ (message queue)
- MinIO (object storage)

**Usage:**
```powershell
.\devops\scripts\start-infrastructure.ps1
```

**Best for:** Local service development with Docker infrastructure

#### `start-docker.ps1`
Starts all services (infrastructure + microservices) in Docker containers.

**Usage:**
```powershell
.\devops\scripts\start-docker.ps1
```

**Best for:** Full Docker deployment testing

#### `stop-services.ps1`
Stops all running Docker services and removes containers.

**Usage:**
```powershell
.\devops\scripts\stop-services.ps1
```

#### `test-env.ps1`
Tests environment detection and displays current configuration.

**Usage:**
```powershell
.\devops\scripts\test-env.ps1
```

### Shell Scripts (Linux/macOS)

#### `deploy.sh`
Production deployment script for Linux environments.

**Usage:**
```bash
./devops/scripts/deploy.sh
```

#### `setup-db.sql`
Database initialization script with required schemas and seed data.

## 🏗️ Docker Compose Files

- **`docker-compose.yml`** - Legacy compose file (in devops directory)
- **`../docker-compose.yaml`** - Main compose file for full deployment
- **`../docker-compose.infrastructure.yaml`** - Infrastructure-only deployment

## 🌍 Environment Support

The scripts automatically detect and support:

- **Local**: Traditional local development
- **Hybrid**: Infrastructure in Docker + Services locally (recommended)
- **Docker**: Full containerized deployment

Environment detection is handled by the `EnvLoader` utility in each service.

## 📋 Prerequisites

### For PowerShell Scripts:
- Windows with PowerShell 7+
- Docker Desktop
- .NET 9 SDK (for local development)

### For Shell Scripts:
- Linux/macOS with Bash
- Docker & Docker Compose
- .NET 9 SDK (for local development)

## 🔧 Common Workflows

### Daily Development (Recommended)
```powershell
# 1. Start infrastructure
.\devops\scripts\start-infrastructure.ps1

# 2. Run services locally for debugging
cd src/backend/UserService/UserService.Api
dotnet run

# 3. Stop when done
.\devops\scripts\stop-services.ps1
```

### Testing Full Docker Setup
```powershell
# 1. Start everything in Docker
.\devops\scripts\start-docker.ps1

# 2. Test via API Gateway (port 8000)
# 3. Stop when done
.\devops\scripts\stop-services.ps1
```

## 📚 Related Documentation

- [Environment Setup Guide](../docs/ENVIRONMENT_GUIDE.md)
- [Architecture Overview](../docs/ARCHITECTURE_OVERVIEW.md)
- [Main Documentation](../docs/README.md)

## 🤝 Contributing

When adding new scripts:

1. Place them in the appropriate subdirectory
2. Follow the naming convention: `action-target.{ps1|sh}`
3. Add documentation to this README
4. Test on all supported platforms
