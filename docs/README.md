# LeadSheet Ecommerce Documentation

## QuickStart

### Hybrid Development (Recommended)
```powershell
# Terminal 1: Start infrastructure
.\devops\scripts\start-infrastructure.ps1

# Terminal 2-N: Run services locally
cd src/backend/UserService/UserService.Api
dotnet run
```

### Full Docker
```powershell
.\devops\scripts\start-docker.ps1
```

See [ENVIRONMENT_GUIDE.md](./ENVIRONMENT_GUIDE.md) for complete setup instructions.

## DocumentationIndex

Complete documentation organized by purpose:

- [INDEX.md](./INDEX.md) - Full documentation index

## ProjectStructure

```
LeadSheetEcommerce/
├── docs/
│   ├── services/              # Service documentation
│   ├── architecture/          # Architecture patterns
│   ├── integration/           # Integration patterns
│   ├── operations/            # Deployment, monitoring, DB
│   ├── reference/             # APIs, events, constants
│   └── guide/                 # Development guides
├── src/
│   ├── backend/               # Microservices
│   │   ├── ApiGateway/
│   │   ├── UserService/
│   │   ├── FileStorageService/
│   │   ├── LeadService/
│   │   ├── OrderService/
│   │   └── PaymentService/
│   └── frontend/              # Angular application
└── devops/
    ├── scripts/               # Development scripts
    └── docker-compose*.yaml   # Docker orchestration
```

## Technology

- ASP.NET Core 9.0
- Entity Framework Core 9.0
- PostgreSQL 15
- MinIO (S3-compatible storage)
- RabbitMQ (messaging)
- OpenIddict (OAuth2)
- Ocelot (API Gateway)
- Angular 18
