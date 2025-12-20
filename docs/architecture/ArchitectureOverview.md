# ArchitectureOverview

## SystemContext

**Problem Domain**: LeadSheet E-commerce is a microservices-based platform for selling, delivering, and managing digital music leadsheets and related digital assets.

**System Boundaries**:
- **Primary Users**: Musicians, composers, music educators purchasing and managing leadsheets
- **External Clients**: Angular SPA frontend, mobile applications (future), third-party integrations
- **Entry Point**: All client requests flow through API Gateway (Ocelot)

**External Systems**:
- **MinIO**: S3-compatible object storage for file bodies (bucket: `leadsheet-files`)
- **PostgreSQL**: Relational database cluster with separate logical databases per service
- **RabbitMQ**: Message broker for asynchronous inter-service communication
- **Redis**: Distributed cache for session data and temporary storage
- **Payment Provider**: External payment processing (Stripe integration patterns)

**Identity & Access**: OpenIddict OAuth2/OIDC server hosted in UserService provides centralized authentication.

## ArchitectureStyle

**Pattern**: Microservices Architecture with Domain-Driven Design principles

**Key Characteristics**:
- **Independent Deployability**: Each service is independently deployable with its own database
- **Data Isolation**: Database-per-service pattern (6 logical databases on shared PostgreSQL cluster)
- **API Gateway**: Ocelot-based centralized entry point for all client traffic
- **Service Discovery**: Environment-based configuration with `IServiceUriProvider` abstraction

**Communication Patterns**:

*Synchronous (HTTP/REST)*:
- Client → API Gateway → Services (request-response)
- Service-to-Service via named `HttpClient` instances
- Configuration: Double-indirection pattern (appsettings references environment variables)
- Ports: Development (5041, 5134, 5240, 5094, 5085, 5141) | Docker (8000, 5000-5003, 5240)

*Asynchronous (Event-Driven)*:
- RabbitMQ with fanout/topic exchanges
- Integration events: `FileUploadedIntegrationEvent`, `PaymentProcessedEvent`, `OrderCreatedEvent`
- Consumer pattern: Background services with ACK/NACK, automatic reconnection
- Exchange naming: `{service}.events` (e.g., `filestorage.events`, `userservice.events`)

**Internal Architecture (Per Service)**:
- **Clean Architecture**: Api → Application → Domain → Infrastructure layers
- **CQRS**: MediatR-based command/query separation
- **Domain Models**: Rich domain entities in FileStorageService, entity-based in others
- **Validation**: FluentValidation for request validation
- **Persistence**: Entity Framework Core with code-first migrations

## HighLevelComponentView

**Microservices** (6 services):

| Service | Port (Dev/Docker) | Database | Primary Responsibilities |
|---------|-------------------|----------|-------------------------|
| **ApiGateway** | 5041 / 8000 | None | Ocelot routing, authentication forwarding, `/connect/*` OAuth2 proxying |
| **UserService** | 5134 / 5000 | UsersDB | OpenIddict OAuth2/OIDC server, user identity, profiles, avatar management |
| **FileStorageService** | 5240 / 5240 | FileStorageDB | MinIO file operations, file metadata, event publishing, object key management |
| **LeadService** | 5094 / 5003 | LeadDB | Leadsheet catalog, metadata, pricing, audio previews, ratings |
| **PaymentService** | 5085 / 5002 | PaymentDB | Payment intents, Stripe integration, product catalog, transaction records |
| **OrderService** | 5141 / 5001 | OrderDB | Order management, delivery file coordination, purchase history |

**Shared Infrastructure**:

| Component | Technology | Purpose | Accessibility |
|-----------|-----------|---------|---------------|
| **Database Cluster** | PostgreSQL 15 | 6 logical databases (UsersDB, FileStorageDB, LeadDB, PaymentDB, OrderDB, SheetImageDB) | Container: leadsheet-db, Port: 5432 |
| **Message Broker** | RabbitMQ 3 (management) | Asynchronous integration events, pub/sub messaging | Ports: 5672 (AMQP), 15672 (UI) |
| **Object Storage** | MinIO | File storage with S3-compatible API, buckets: leadsheet-files, leadsheet-user-files | Ports: 9000 (API), 9001 (Console) |
| **Cache** | Redis 7.2 | Session data, distributed cache | Port: 6379 |
| **Monitoring** | Prometheus/Grafana | Metrics collection, visualization, alerting | Prometheus: 9090, Grafana: 3000 |
| **Tracing** | Jaeger | Distributed tracing, request flow analysis | Port: 16686 |
| **Logging** | Loki | Centralized log aggregation | Port: 3100 |
| **Admin UI** | pgAdmin 4 | PostgreSQL database administration | Port: 5050 |

## ArchitectureDiagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                          External Clients                          │
│                  (Angular SPA, Mobile, Scripts)                    │
└────────────────────────────────┬────────────────────────────────────┘
                                 │ HTTPS/HTTP
                                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│                        API Gateway (Ocelot)                        │
│                         Port: 5041 / 8000                          │
│  • Route matching & forwarding  • Auth token propagation          │
│  • /connect/* → UserService     • Health checks                   │
└────┬─────────┬─────────┬──────────┬─────────┬──────────────────────┘
     │         │         │          │         │
     │         │         │          │         │
     ▼         ▼         ▼          ▼         ▼
┌─────────┐ ┌──────┐ ┌──────┐ ┌────────┐ ┌───────┐
│  User   │ │ File │ │ Lead │ │Payment │ │ Order │
│ Service │ │Storage│ │Service│ │Service │ │Service│
│  :5134  │ │ :5240│ │ :5094│ │  :5085 │ │ :5141 │
└────┬────┘ └───┬──┘ └───┬──┘ └────┬───┘ └───┬───┘
     │          │        │         │         │
     │ HTTP     │        │         │         │  HTTP Service-to-Service
     └──────────┼────────┼─────────┼─────────┘  (via IServiceUriProvider)
                │        │         │
     ┌──────────┴────────┴─────────┴───────────┐
     │                                         │
     ▼                                         ▼
┌─────────────────────────────────┐  ┌─────────────────────────────┐
│   PostgreSQL Cluster            │  │    RabbitMQ Broker          │
│   Container: leadsheet-db       │  │    Exchanges & Queues       │
│   Port: 5432                    │  │    Ports: 5672, 15672       │
│                                 │  │                             │
│  • UsersDB                      │  │  • filestorage.events       │
│  • FileStorageDB                │  │  • userservice.events       │
│  • LeadDB                       │  │  • payment.events           │
│  • PaymentDB                    │  │  • order.events             │
│  • OrderDB                      │  │                             │
└─────────────────────────────────┘  └──────────┬──────────────────┘
                                                 │ Async Events
                                                 │ (pub/sub)
                                                 ▼
                                     ┌─────────────────────────┐
                                     │   Event Consumers       │
                                     │   (Background Services) │
                                     │  • File upload events   │
                                     │  • Payment events       │
                                     │  • Order events         │
                                     └─────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                       Supporting Infrastructure                     │
├─────────────────────────────────────────────────────────────────────┤
│  MinIO (S3)          │  Redis Cache       │  Monitoring Stack      │
│  Ports: 9000, 9001   │  Port: 6379        │  Prometheus, Grafana   │
│  Buckets:            │  Session data      │  Jaeger, Loki         │
│  • leadsheet-files   │  Temp cache        │  pgAdmin              │
└─────────────────────────────────────────────────────────────────────┘
```

## CrossCuttingConcerns

### Authentication and Authorization

**Implementation**: OpenIddict OAuth2/OIDC Server in UserService

**Token Flow**:
1. Client requests tokens via `/connect/token` (proxied through ApiGateway)
2. UserService (OpenIddict) validates credentials against UsersDB
3. Issues JWT access tokens and refresh tokens
4. ApiGateway forwards bearer tokens to downstream services
5. Services validate JWT using OpenIddict validation middleware

**Configuration**:
- **Endpoints**: `/connect/token`, `/connect/authorize`, `/connect/userinfo`, `/connect/introspect`, `/connect/logout`
- **Flows**: Password, Authorization Code (PKCE), Refresh Token, Client Credentials
- **Scopes**: `email`, `profile`, `roles`, `userservice_api`, `files_api`
- **Token Format**: JWT (not encrypted JWE) with ephemeral signing keys in development
- **Storage**: OpenIddict entities stored in UsersDB (applications, authorizations, scopes, tokens)

### Logging and Monitoring

**Structured Logging** (Serilog):
- Console output (JSON format for production)
- File logging: `C:\ProjectLogs\{ServiceName}\{service}-.log` (rolling daily)
- Loki integration for centralized log aggregation
- Enrichment: Thread ID, environment name, correlation ID

**Metrics** (Prometheus):
- Service-level metrics: Request rate, error rate, latency
- Infrastructure metrics: Database connections, RabbitMQ queue depth, MinIO operations
- Custom business metrics: User registrations, file uploads, orders created

**Distributed Tracing** (Jaeger + OpenTelemetry):
- Request flow visualization across services
- HTTP and RabbitMQ instrumentation
- Correlation ID propagation

**Dashboards** (Grafana):
- System overview: All services health and performance
- Service-specific: Detailed metrics per microservice
- Infrastructure: Database, cache, message broker status

### Configuration Management

**Double-Indirection Pattern**:
```json
// appsettings.json stores environment variable KEYS
{
  "Database": {
    "ConnectionString": "DATABASE_CONNECTION_STRING"
  },
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST",
    "Port": "RABBITMQ_PORT"
  }
}
```

```bash
# .env or environment provides actual VALUES
DATABASE_CONNECTION_STRING=Host=leadsheet-db;Port=5432;Database=UsersDB;...
RABBITMQ_HOST=rabbitmq
RABBITMQ_PORT=5672
```

**Service Discovery**:
- `IServiceUriProvider` abstracts service URL resolution
- `ServiceNames` constants for consistent naming
- `ServicePorts` constants align with launchSettings.json
- Environment-aware: Development (localhost:port) vs Docker (service-name:port)

### Error Handling and Resilience

**HTTP Communication**:
- Named `HttpClient` instances per service
- Configurable timeouts (default 30s, file uploads 5min)
- Retry logic via Polly policies (configurable)
- Circuit breaker patterns for service failures

**Message Processing**:
- RabbitMQ ACK/NACK with manual acknowledgment
- Automatic reconnection on connection loss
- Dead letter queues for failed messages
- Idempotent event handlers (safe to replay)

**Health Checks**:
- Endpoints: `/health` (general), `/health/ready` (dependencies), `/health/live` (liveness)
- Checks: Database connectivity, RabbitMQ connection, MinIO accessibility, Redis availability
- Used by Docker health checks and Kubernetes probes

### Security

**Secrets Management**:
- Development: `.env.local` files (not in repository)
- Docker: `.env.docker` mounted as volume
- Production: Kubernetes secrets or Azure Key Vault
- No hardcoded credentials in source code

**Transport Security**:
- HTTPS for external-facing endpoints (API Gateway)
- TLS for UserService `/connect/*` endpoints (OpenIddict requirement)
- Internal service-to-service: HTTP in trusted network

**Database Security**:
- Per-service database users with minimal permissions
- Connection string encryption in production
- No shared schemas between services

## KeyArchitectureDecisions

### ADR-001: Single API Gateway with Ocelot
**Decision**: Use Ocelot as single entry point for all client traffic
**Rationale**: 
- Simplifies client configuration (single endpoint)
- Centralized cross-cutting concerns (logging, rate limiting)
- Auth token forwarding without client awareness
- Special routing for OAuth2 `/connect/*` endpoints

**Implementation**: `ApiGateway` service with JSON configuration for route mapping

### ADR-002: Database Per Service Pattern
**Decision**: Each service owns its database (6 logical databases on shared PostgreSQL cluster)
**Rationale**:
- Data ownership boundaries align with service boundaries
- Independent schema evolution and migrations
- Technology choice flexibility per service
- Failure isolation

**Trade-off**: Eventual consistency between services via events (no distributed transactions)

### ADR-003: MinIO for Object Storage
**Decision**: Use MinIO S3-compatible storage for file bodies
**Rationale**:
- S3-compatible API (industry standard)
- Self-hosted (data sovereignty)
- Scalable object storage
- Docker-friendly deployment

**Object Key Structure**: Business-aligned shallow hierarchy
- Pattern: `{entityType}/{entityId}/{purpose}/{fileId}.{ext}`
- Example: `users/01234-guid/avatar/56789-guid.png`
- Example: `leadsheets/98765-guid/main/abcde-guid.pdf`

### ADR-004: Configuration Double-Indirection
**Decision**: appsettings.json stores environment variable keys, not values
**Rationale**:
- Secrets never in repository
- Same codebase across environments
- Environment-specific values in `.env` or container config
- Clear separation of configuration structure and values

**Pattern**: `appsettings.json` → env key → `.env` → actual value

### ADR-005: RabbitMQ for Asynchronous Communication
**Decision**: Event-driven integration via RabbitMQ
**Rationale**:
- Decouple services (temporal and spatial)
- Reliable message delivery (ACK/NACK, persistence)
- Fanout pattern for multiple consumers
- Built-in retry and dead letter queue support

**Exchange Strategy**: Service-specific exchanges (`{service}.events`) with fanout type

### ADR-006: Centralized Authentication (OpenIddict)
**Decision**: UserService hosts OpenIddict OAuth2/OIDC server
**Rationale**:
- Standard OAuth2 flows (password, authorization code, refresh)
- Token-based stateless authentication
- Extensible to third-party providers (Google, etc.)
- Industry-standard protocol

**Implementation**: JWT tokens (not encrypted), database-backed token store, PKCE for auth code flow

### ADR-007: Clean Architecture with CQRS
**Decision**: Layered architecture (Api → Application → Domain → Infrastructure) with MediatR
**Rationale**:
- Clear separation of concerns
- Testable business logic
- Command/query separation (CQRS)
- Domain-driven design where appropriate (FileStorageService)

**Layers**: Controllers → MediatR Handlers → Domain Entities → EF Core Repositories

## ArchitectureConstraints

### Technical Constraints

**Port Alignment**:
- Development ports must match `ServicePorts` constants and `launchSettings.json`
- Docker ports must align with service URLs in `docker-compose.yaml`
- Environment variables must reference correct ports: `{SERVICE}_SERVICE_URL`
- Misalignment causes service discovery failures

**Infrastructure Dependencies** (Required for Startup):
- **PostgreSQL**: All services require database connectivity at startup
- **RabbitMQ**: Services with event publishing/consuming fail gracefully but log errors
- **MinIO**: FileStorageService requires bucket existence (auto-created if possible)
- **Redis**: UserService and FileStorageService use for caching (optional but recommended)

**OAuth2/OIDC Requirements**:
- UserService `/connect/*` endpoints must be accessible via HTTPS in production
- ApiGateway must route `/connect/*` to UserService without transformation
- Token signing certificates required in production (development uses ephemeral keys)
- Refresh token flow requires database persistence (OpenIddict entities)

**Database Constraints**:
- Each service requires its own logical database (6 total)
- Migrations are service-local (run per service)
- No cross-database queries or foreign keys
- Connection strings must specify correct database name

**File Storage Constraints**:
- MinIO bucket naming: `leadsheet-files`, `leadsheet-user-files`
- Object keys follow strict pattern: `{entityType}/{entityId}/{purpose}/{fileId}.{ext}`
- Maximum file sizes enforced at application layer (not infrastructure)
- File metadata stored in FileStorageDB, bodies in MinIO (eventual consistency)

### Operational Constraints

**Deployment**:
- Docker Compose profiles required for selective service startup
- Profile names: `infrastructure`, `gateway`, `user`, `filestorage`, `lead`, `payment`, `order`, `all`
- Kubernetes deployments require ConfigMaps and Secrets per service
- Health check dependencies in docker-compose.yaml determine startup order

**Configuration**:
- Environment variables must be set before service startup
- Double-indirection pattern requires both `appsettings.json` keys and `.env` values
- Missing environment variables cause startup failures (fail-fast)
- `IServiceUriProvider` resolution depends on `ASPNETCORE_ENVIRONMENT` and `DOTNET_RUNNING_IN_CONTAINER`

**Scaling**:
- Stateless services (all except UserService session state in Redis)
- Database connection pooling limits per service instance
- RabbitMQ queue consumers scale by adding service instances
- MinIO scales independently (clustered MinIO not configured)

### Development Constraints

**Local Development**:
- Requires Docker Desktop for infrastructure services
- Ports 5000-5300 range must be available
- `devops/scripts/start-infrastructure.ps1` starts only infrastructure
- Services can run in IDE (Visual Studio/Rider) or Docker

**Testing**:
- Integration tests require running infrastructure (Docker Compose)
- Unit tests use in-memory databases (no infrastructure needed)
- End-to-end tests require full stack (all profiles)

### Known Limitations

**No Distributed Transactions**:
- Cross-service data consistency is eventual (event-driven)
- Compensating transactions must be implemented manually
- Example: Payment success but order creation fails → requires manual reconciliation

**Single PostgreSQL Cluster**:
- All databases on one cluster (not truly independent)
- Cluster failure affects all services
- Recommended: Separate PostgreSQL instances per service in production

**Message Ordering**:
- RabbitMQ does not guarantee message ordering across consumers
- Event handlers must be idempotent
- Race conditions possible with concurrent events

**File Consistency**:
- File metadata (DB) and file body (MinIO) eventual consistency
- Upload success in MinIO but DB failure leaves orphaned file
- Cleanup jobs required for orphaned files
