# LeadSheet Ecommerce Documentation Index

## QuickStart

**New Developers:**
1. [ENVIRONMENT_GUIDE.md](./ENVIRONMENT_GUIDE.md) - Set up local development
2. [architecture/ArchitectureOverview.md](./architecture/ArchitectureOverview.md) - System architecture and design decisions
3. [architecture/SystemDesignOverview.md](./architecture/SystemDesignOverview.md) - Service interactions and execution flows
4. [guide/lead_sheet_ecommerce_dev_guide.md](./guide/lead_sheet_ecommerce_dev_guide.md) - Development workflows
5. Service documentation under `services/`

**Operations:**
- [operations/Deployment-Guide.md](./operations/Deployment-Guide.md) - Deployment strategies and environments
- [operations/Monitoring-Logging.md](./operations/Monitoring-Logging.md) - Observability and alerting
- [operations/Database-Management.md](./operations/Database-Management.md) - Database operations

## ServiceDocumentation

Each service has comprehensive documentation:

- [services/ApiGateway/ServiceDocumentation.md](./services/ApiGateway/ServiceDocumentation.md)
- [services/UserService/ServiceDocumentation.md](./services/UserService/ServiceDocumentation.md)
- [services/FileStorageService/ServiceDocumentation.md](./services/FileStorageService/ServiceDocumentation.md)
- [services/LeadService/ServiceDocumentation.md](./services/LeadService/ServiceDocumentation.md)
- [services/PaymentService/ServiceDocumentation.md](./services/PaymentService/ServiceDocumentation.md)
- [services/OrderService/ServiceDocumentation.md](./services/OrderService/ServiceDocumentation.md)

## Architecture

**High-Level Documentation:**
- [architecture/ArchitectureOverview.md](./architecture/ArchitectureOverview.md) - Complete system architecture, decisions, and constraints
- [architecture/SystemDesignOverview.md](./architecture/SystemDesignOverview.md) - Service responsibilities, communication flows, and execution patterns

**Detailed Patterns:**
- [architecture/Gateway-First-Authentication.md](./architecture/Gateway-First-Authentication.md) - OAuth2/OIDC authentication flow
- [architecture/Service-Communication-Setup.md](./architecture/Service-Communication-Setup.md) - HTTP and event-driven communication
- [architecture/File-Access-Patterns-in-Microservices.md](./architecture/File-Access-Patterns-in-Microservices.md) - File storage patterns

## Integration

- [integration/Cross-Service-Communication.md](./integration/Cross-Service-Communication.md) - HTTP/REST service-to-service communication
- [integration/Event-Driven-Architecture.md](./integration/Event-Driven-Architecture.md) - RabbitMQ event-driven messaging patterns
- [services/FileStorageService/Integration-Guide.md](./services/FileStorageService/Integration-Guide.md) - FileStorageService integration patterns

## Reference

- [reference/API-Endpoints.md](./reference/API-Endpoints.md) - API documentation
- [reference/Constants-and-Configuration.md](./reference/Constants-and-Configuration.md) - Configuration patterns
- [reference/Event-Catalog.md](./reference/Event-Catalog.md) - Event definitions
