# LeadSheet E-commerce Platform

A modern microservices-based e-commerce platform built with .NET 9, Angular, and Docker.

## 🚀 Quick Start

### For Development (Recommended)
```powershell
# Start infrastructure services only
.\devops\scripts\start-infrastructure.ps1

# Run services locally for debugging
# Services will automatically detect hybrid environment
```

### For Full Docker Deployment
```powershell
# Start all services in Docker
.\devops\scripts\start-docker.ps1
```

### Stop All Services
```powershell
.\devops\scripts\stop-services.ps1
```

## 📚 Documentation

Complete documentation is available in the [`docs/`](./docs/) directory:

- **[📖 Documentation Index](./docs/README.md)** - Complete documentation overview
- **[🌍 Environment Guide](./docs/ENVIRONMENT_GUIDE.md)** - Development environment setup
- **[🏛️ Architecture Overview](./docs/ARCHITECTURE_OVERVIEW.md)** - System architecture
- **[🔧 Scripts](./docs/scripts/)** - Development and deployment scripts

## 🏗️ Architecture

### Microservices
- **API Gateway** (Ocelot) - Request routing and load balancing
- **User Service** - User management with OpenIddict authentication
- **File Storage Service** - File upload/download with MinIO
- **Lead Service** - Lead management and tracking
- **Order Service** - Order processing and management
- **Payment Service** - Payment processing

### Frontend
- **Angular Application** - Modern SPA with TypeScript

### Infrastructure
- **PostgreSQL** - Primary database
- **Redis** - Caching and sessions
- **RabbitMQ** - Message queue
- **MinIO** - Object storage

## 🛠️ Technology Stack

- **.NET 9** - Backend microservices
- **Angular 18+** - Frontend SPA
- **OpenIddict** - Authentication server
- **Ocelot** - API Gateway
- **Entity Framework Core** - Data access
- **Docker & Docker Compose** - Containerization
- **PostgreSQL** - Database
- **Redis** - Cache
- **RabbitMQ** - Messaging
- **MinIO** - Object storage

## 🌍 Environment Support

The platform supports multiple development environments:

- **Local**: Traditional local development
- **Hybrid**: Infrastructure in Docker + Services locally (recommended)
- **Docker**: Full containerized deployment

Environment detection is automatic via the `EnvLoader` utility.

## 📋 Prerequisites

- .NET 9 SDK
- Node.js 18+
- Docker Desktop
- PowerShell 7+ (for scripts)

## 🤝 Contributing

1. Read the [Environment Guide](./docs/ENVIRONMENT_GUIDE.md)
2. Set up your development environment
3. Review the [Architecture Overview](./docs/ARCHITECTURE_OVERVIEW.md)
4. Start with hybrid development for the best debugging experience

## 📄 License

This project is licensed under the MIT License.

---

For detailed setup instructions and architecture documentation, visit the [`docs/`](./docs/) directory.
