# LeadSheet E-commerce Documentation

This directory contains all the documentation for the LeadSheet E-commerce microservices project.

## 📚 Documentation Index

### Architecture & Design
- **[ARCHITECTURE_OVERVIEW.md](./ARCHITECTURE_OVERVIEW.md)** - High-level system architecture and microservices design
- **[SYSTEM_DESIGN.md](./SYSTEM_DESIGN.md)** - Detailed system design patterns and principles
- **[INFRASTRUCTURE_DESIGN.md](./INFRASTRUCTURE_DESIGN.md)** - Infrastructure components and deployment architecture
- **[Gateway-First-Authentication.md](./architecture/Gateway-First-Authentication.md)** - Centralized authentication pattern with API Gateway

### Development & Environment
- **[ENVIRONMENT_GUIDE.md](./ENVIRONMENT_GUIDE.md)** - Complete guide for setting up development environments
  - Local Development Setup
  - Hybrid Development (Docker + Local)
  - Full Docker Deployment
  - Environment Variables Configuration

### Development Scripts
All development and deployment scripts are located in the [`devops/scripts/`](../devops/scripts/) directory:

- **[start-infrastructure.ps1](../devops/scripts/start-infrastructure.ps1)** - Start only infrastructure services (PostgreSQL, Redis, RabbitMQ, MinIO)
- **[start-docker.ps1](../devops/scripts/start-docker.ps1)** - Start all services in Docker
- **[stop-services.ps1](../devops/scripts/stop-services.ps1)** - Stop all running Docker services
- **[test-env.ps1](../devops/scripts/test-env.ps1)** - Test environment detection and configuration

## 🚀 Quick Start

1. **For Local Development with Docker Infrastructure:**
   ```powershell
   # Start infrastructure only
   .\devops\scripts\start-infrastructure.ps1
   
   # Run your services locally for debugging
   # Uses .env.local for configuration
   ```

2. **For Full Docker Development:**
   ```powershell
   # Start all services in Docker
   .\devops\scripts\start-docker.ps1
   
   # Uses .env.docker for configuration
   ```

3. **Stop All Services:**
   ```powershell
   .\devops\scripts\stop-services.ps1
   ```

## 🏗️ Project Structure

```
LeadSheetEcommerce/
├── docs/                          # 📚 All documentation
├── devops/                        # � DevOps and deployment
│   ├── scripts/                   # 🔧 Development & deployment scripts
│   └── docker-compose.yml         # � Docker orchestration
├── src/
│   ├── backend/                   # 🔧 Microservices
│   │   ├── ApiGateway/           # 🚪 Ocelot API Gateway
│   │   ├── UserService/          # 👤 User management + OpenIddict
│   │   ├── FileStorageService/   # 📁 File storage + MinIO
│   │   ├── LeadService/          # 📋 Lead management
│   │   ├── OrderService/         # 🛒 Order management
│   │   └── PaymentService/       # 💳 Payment processing
│   └── frontend/                  # 🎨 Angular frontend
├── devops/                        # 🐳 DevOps configurations
├── .env.local                     # 🌍 Local development environment
├── .env.docker                    # 🐳 Docker environment
└── docker-compose*.yaml          # 🐳 Docker orchestration
```

## 🔧 Environment Types

The project supports three development environments:

- **Local**: Run everything locally (minimal Docker usage)
- **Hybrid**: Infrastructure in Docker + Services locally (recommended for development)
- **Docker**: Everything runs in Docker containers

The `EnvLoader` automatically detects the environment and loads the appropriate configuration.

## 📖 Additional Resources

- Each microservice has its own README.md with service-specific documentation
- Check the main [README.md](../README.md) for project overview
- Review [ENVIRONMENT_GUIDE.md](./ENVIRONMENT_GUIDE.md) for detailed environment setup instructions

## 🤝 Contributing

When adding new documentation:

1. Place architectural docs in the root `docs/` directory
2. Place development scripts in `docs/scripts/`
3. Update this README.md index
4. Keep service-specific documentation in the respective service directories
