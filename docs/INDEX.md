# LeadSheet E-commerce Documentation Index

Welcome to the LeadSheet E-commerce platform documentation. This documentation provides comprehensive guides for developers, operators, and maintainers.

## 📋 **Documentation Structure**

### **Core Documentation**
- [`README.md`](./README.md) - Project overview and quick start
- [`ARCHITECTURE_OVERVIEW.md`](./ARCHITECTURE_OVERVIEW.md) - High-level system architecture
- [`SYSTEM_DESIGN.md`](./SYSTEM_DESIGN.md) - Detailed system design patterns
- [`INFRASTRUCTURE_DESIGN.md`](./INFRASTRUCTURE_DESIGN.md) - Infrastructure and deployment

### **Development Guides** (`/guide/`)
- [`lead_sheet_ecommerce_dev_guide.md`](./guide/lead_sheet_ecommerce_dev_guide.md) - Complete development guide
- [`ENVIRONMENT_GUIDE.md`](./ENVIRONMENT_GUIDE.md) - Environment setup and configuration

### **Architecture Documentation** (`/architecture/`)
- [`Gateway-First-Authentication.md`](./architecture/Gateway-First-Authentication.md) - Authentication flow design
- [`Service-Communication-Setup.md`](./architecture/Service-Communication-Setup.md) - Inter-service communication patterns

### **Service-Specific Documentation** (`/services/`)
- [`FileStorageService/`](./services/FileStorageService/) - File storage patterns and integration
- [`UserService/`](./services/UserService/) - User management and authentication
- [`ApiGateway/`](./services/ApiGateway/) - Gateway configuration and routing

### **Integration Patterns** (`/integration/`)
- [`Event-Driven-Architecture.md`](./integration/Event-Driven-Architecture.md) - RabbitMQ messaging patterns
- [`Cross-Service-Communication.md`](./integration/Cross-Service-Communication.md) - Service discovery and HTTP communication
- [`File-Storage-Integration.md`](./integration/File-Storage-Integration.md) - Complete file operations workflow

### **Operations** (`/operations/`)
- [`Deployment-Guide.md`](./operations/Deployment-Guide.md) - Docker and production deployment
- [`Monitoring-Logging.md`](./operations/Monitoring-Logging.md) - Observability and troubleshooting
- [`Database-Management.md`](./operations/Database-Management.md) - Database setup and migrations

### **Reference** (`/reference/`)
- [`Constants-and-Configuration.md`](./reference/Constants-and-Configuration.md) - System constants and config patterns
- [`API-Endpoints.md`](./reference/API-Endpoints.md) - Complete API reference
- [`Event-Catalog.md`](./reference/Event-Catalog.md) - Domain and integration events

## 🚀 **Quick Navigation**

### **For New Developers**
1. Start with [`README.md`](./README.md) for project overview
2. Follow [`ENVIRONMENT_GUIDE.md`](./ENVIRONMENT_GUIDE.md) for setup
3. Read [`lead_sheet_ecommerce_dev_guide.md`](./guide/lead_sheet_ecommerce_dev_guide.md) for development workflows
4. Reference [`ARCHITECTURE_OVERVIEW.md`](./ARCHITECTURE_OVERVIEW.md) for system understanding

### **For Integration Work**
1. [`Cross-Service-Communication.md`](./integration/Cross-Service-Communication.md) - Service integration patterns
2. [`Event-Driven-Architecture.md`](./integration/Event-Driven-Architecture.md) - Messaging patterns
3. [`File-Storage-Integration.md`](./integration/File-Storage-Integration.md) - File operations

### **For Operations Teams**
1. [`Deployment-Guide.md`](./operations/Deployment-Guide.md) - Production deployment
2. [`Monitoring-Logging.md`](./operations/Monitoring-Logging.md) - System monitoring
3. [`Database-Management.md`](./operations/Database-Management.md) - Database operations

## 🔄 **Documentation Updates**

This documentation is maintained alongside the codebase and follows these principles:

- **Living Documentation**: Updated with code changes
- **Architecture Decision Records**: Major decisions documented with context
- **Practical Examples**: Real-world usage patterns and code samples
- **Cross-Referenced**: Links to related coding instructions and implementation

## 📚 **Related Resources**

- **Coding Instructions**: [`../.github/copilot-instructions.md`](../.github/copilot-instructions.md) - Development patterns and conventions
- **API Documentation**: Generated from OpenAPI specifications
- **Source Code**: [`../src/`](../src/) - Implementation reference
