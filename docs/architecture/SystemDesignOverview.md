# SystemDesignOverview

## ServiceResponsibilities

### ApiGateway (Ocelot)
**Primary Role**: Unified entry point and request router

**Capabilities**:
- HTTP route matching and forwarding to downstream services
- Bearer token propagation (Authorization header)
- Special routing: `/connect/*` → UserService (OAuth2 endpoints)
- Rate limiting and throttling (configurable per route)
- Request/response transformation (if needed)
- Centralized logging and monitoring
- Health check aggregation

**Dependencies**: UserService, FileStorageService (direct routing)

### UserService (Identity & Access)
**Primary Role**: User identity management and OAuth2 authentication server

**Capabilities**:
- OpenIddict OAuth2/OIDC server implementation
  - Token endpoints: `/connect/token`, `/connect/authorize`, `/connect/userinfo`
  - Supported flows: Password, Authorization Code (PKCE), Refresh Token, Client Credentials
  - JWT token issuance with configurable scopes and claims
- User registration and profile management
- Avatar file reference management (file body in FileStorageService)
- User authentication and credential validation
- Role and permission management
- Integration events: `UserCreatedEvent`, `UserAvatarUpdatedEvent`

**Database**: UsersDB (users, profiles, OpenIddict entities: applications, tokens, authorizations)
**Dependencies**: FileStorageService (avatar uploads), RabbitMQ (event publishing/consuming)

### FileStorageService (File Management)
**Primary Role**: Centralized file storage and metadata management

**Capabilities**:
- File upload to MinIO with multipart support
- Business-aligned object key generation (`{entityType}/{entityId}/{purpose}/{fileId}`)
- File metadata storage (database) with access policies
- Domain-driven design: Rich entities (StoredFile, ObjectKey, AccessPolicy, FilePurpose)
- Event publishing: `FileUploadedIntegrationEvent` to RabbitMQ
- File retrieval via pre-signed URLs or direct streaming
- Temporary file cleanup (purpose-based expiration)
- Cross-service file coordination (avatar, leadsheet files, delivery files)

**Database**: FileStorageDB (file metadata, access logs)
**Storage**: MinIO buckets (`leadsheet-files`, `leadsheet-user-files`)
**Dependencies**: MinIO (required), RabbitMQ (event publishing), UserService (authorization via HTTP)

### LeadService (Catalog Management)
**Primary Role**: Leadsheet catalog and product management

**Capabilities**:
- Leadsheet metadata (title, composer, genre, difficulty, key)
- Pricing and licensing information
- Audio preview management (file references via FileStorageService)
- Search and filtering by metadata
- Rating and review aggregation
- Leadsheet availability and inventory
- Integration with FileStorageService for main score files

**Database**: LeadDB (leadsheets, metadata, ratings)
**Dependencies**: FileStorageService (file operations), RabbitMQ (event consuming)

### PaymentService (Transaction Processing)
**Primary Role**: Payment orchestration and transaction management

**Capabilities**:
- Payment intent creation and management
- Stripe API integration (payment processing)
- Product catalog and pricing
- Transaction recording and audit trail
- Refund processing
- Webhook handling for payment confirmations
- Event publishing: `PaymentProcessedEvent`, `PaymentFailedEvent`

**Database**: PaymentDB (payment intents, transactions, products)
**Dependencies**: Stripe API (external), RabbitMQ (event publishing), OrderService coordination

### OrderService (Order Fulfillment)
**Primary Role**: Order lifecycle and delivery coordination

**Capabilities**:
- Order creation and management
- Payment event consumption (from PaymentService)
- Delivery file coordination with FileStorageService
- Purchase history and order tracking
- Order status updates (pending, paid, delivered, failed)
- Watermarked file generation coordination
- Event publishing: `OrderCreatedEvent`, `OrderCompletedEvent`

**Database**: OrderDB (orders, order items, delivery records)
**Dependencies**: PaymentService (payment validation), FileStorageService (delivery files), RabbitMQ (event consuming/publishing)

## CommunicationFlows
- Synchronous HTTP:
  - Clients -> ApiGateway -> UserService/LeadService/PaymentService/OrderService/FileStorageService.
  - Service-to-service via named `HttpClient` using `IServiceUriProvider` (e.g., OrderService calling PaymentService/FileStorageService; LeadService or UserService calling FileStorageService for uploads).
- Asynchronous Events (RabbitMQ):
  - FileStorageService publishes `FileUploadedIntegrationEvent` (consumed by UserService, LeadService, OrderService depending on entity/purpose).
  - PaymentService publishes payment events (e.g., payment processed) consumed by OrderService.
  - OrderService may publish order lifecycle events for downstream handling (e.g., delivery coordination).

## CoreExecutionFlows

### Flow 1: User Authentication (OAuth2 Password Flow)

**Actors**: Client Application, ApiGateway, UserService, PostgreSQL

**Steps**:
1. Client sends POST to `/connect/token` with username, password, grant_type=password
2. ApiGateway routes request to UserService (pattern match on `/connect/*`)
3. UserService OpenIddict middleware intercepts request
4. OpenIddict validates credentials against UsersDB (AspNetUsers table)
5. OpenIddict generates JWT access token and refresh token
6. Tokens stored in OpenIddictTokens table with user association
7. Response with access_token, refresh_token, expires_in, token_type
8. Client stores tokens and includes access_token in Authorization header for subsequent requests

**Subsequent Requests**:
1. Client → ApiGateway with `Authorization: Bearer {access_token}`
2. ApiGateway forwards token to downstream service
3. Service validates JWT signature and claims using OpenIddict validation middleware
4. If valid, request proceeds; if invalid/expired, returns 401 Unauthorized

### Flow 2: Avatar Upload (User Profile Image)

**Actors**: Client, ApiGateway, UserService, FileStorageService, MinIO, RabbitMQ

**Steps**:
1. **Client Request**:
   - POST `/api/users/profile/avatar` with multipart/form-data
   - Bearer token in Authorization header
   
2. **UserService (Receives Upload)**:
   - Validates JWT token, extracts user ID
   - Validates file (size, content type, virus scan)
   - Retrieves user from UsersDB
   
3. **UserService → FileStorageService**:
   - Prepares multipart request with file stream
   - Adds metadata: userId, entityType="user", purpose="avatar", entityId=userId
   - HTTP POST to FileStorageService `/api/files/upload`
   
4. **FileStorageService Processing**:
   - Generates unique FileId (Guid)
   - Creates ObjectKey: `users/{userId}/avatar/{fileId}.{ext}`
   - Uploads file to MinIO bucket `leadsheet-files`
   - Stores metadata in FileStorageDB (StoredFile entity)
   - Returns FileResponseDto with FileId, ObjectKey, URL
   
5. **FileStorageService Event Publishing**:
   - Publishes `FileUploadedIntegrationEvent` to RabbitMQ exchange `filestorage.events`
   - Event contains: fileId, objectKey, userId, purpose, entityType, uploadedAt
   
6. **UserService Event Consumption**:
   - Background service consumes event from queue `userservice.file.uploaded`
   - Filters: entityType="user" AND purpose="avatar" AND userId matches
   - Updates User profile with AvatarFileId and AvatarUrl
   - Commits transaction to UsersDB
   
7. **Response to Client**:
   - UserService returns success response
   - Client displays new avatar image

### Flow 3: Order Creation and Payment

**Actors**: Client, ApiGateway, OrderService, PaymentService, FileStorageService, RabbitMQ

**Steps**:
1. **Order Initiation**:
   - Client POST `/api/orders` with cart items (leadsheet IDs, quantities)
   - OrderService creates Order entity with status="Pending"
   - Stores in OrderDB with order items
   
2. **Payment Intent Creation**:
   - OrderService → PaymentService HTTP POST `/api/payments/intents`
   - Payload: orderId, amount, currency, items
   - PaymentService creates payment intent in PaymentDB
   - PaymentService → Stripe API: Create PaymentIntent
   - Returns clientSecret to OrderService → Client
   
3. **Client Payment Confirmation**:
   - Client uses Stripe JS SDK to confirm payment with clientSecret
   - Stripe processes payment card
   - Stripe webhook calls PaymentService `/api/webhooks/stripe`
   
4. **Payment Webhook Processing**:
   - PaymentService validates webhook signature
   - Updates payment intent status="Succeeded" in PaymentDB
   - Publishes `PaymentProcessedEvent` to RabbitMQ exchange `payment.events`
   
5. **Order Fulfillment**:
   - OrderService consumes `PaymentProcessedEvent` from queue `orderservice.payment.processed`
   - Validates payment matches order
   - Updates order status="Paid"
   
6. **Delivery File Creation**:
   - For each leadsheet in order:
     - OrderService → FileStorageService POST `/api/files/create-watermarked`
     - Payload: sourceLeadsheetId, buyerId, orderId, watermarkText
     - FileStorageService generates watermarked PDF
     - ObjectKey: `orders/{orderId}/delivery/{leadsheetId}/{fileId}.pdf`
     - Stores in MinIO and metadata in FileStorageDB
   - OrderService stores delivery file references
   - Updates order status="Delivered"
   
7. **Order Completion Event**:
   - OrderService publishes `OrderCompletedEvent` to RabbitMQ
   - Consumers update analytics, send confirmation emails, etc.
   
8. **Client Download**:
   - Client GET `/api/orders/{orderId}/download/{leadsheetId}`
   - OrderService validates ownership and order status
   - Returns pre-signed MinIO URL or file stream

### Flow 4: Service Startup and Health Checks

**Sequence** (Docker Compose with health dependencies):

1. **Infrastructure Services Start**:
   - PostgreSQL (leadsheet-db) starts, initializes databases
   - RabbitMQ starts, creates default exchanges
   - MinIO starts, creates buckets
   - Redis starts, loads AOF/RDB
   
2. **Health Check Loops**:
   - Each infrastructure service runs health check command
   - PostgreSQL: `pg_isready -U postgres`
   - RabbitMQ: `rabbitmqctl status`
   - MinIO: `curl http://localhost:9000/minio/health/live`
   - Redis: `redis-cli ping`
   - Once healthy, dependent services can start
   
3. **Application Services Start** (depends_on with condition: service_healthy):
   - UserService waits for PostgreSQL, Redis, RabbitMQ
   - FileStorageService waits for PostgreSQL, MinIO, RabbitMQ
   - LeadService waits for PostgreSQL, RabbitMQ
   - PaymentService waits for PostgreSQL, RabbitMQ
   - OrderService waits for PostgreSQL, RabbitMQ
   
4. **Service Initialization**:
   - Apply EF Core migrations (creates tables if not exist)
   - Connect to RabbitMQ, declare exchanges and queues
   - Initialize HttpClient instances with service discovery
   - Start background services (event consumers)
   - UserService seeds OpenIddict applications (if configured)
   
5. **ApiGateway Start**:
   - Waits for UserService and FileStorageService health
   - Loads Ocelot configuration
   - Initializes route mappings
   - Starts HTTP listener on port 8000
   
6. **Ready State**:
   - All services expose `/health` endpoint returning 200 OK
   - Prometheus begins scraping metrics
   - System ready for client requests

## SystemInteractionDiagrams

### Diagram 1: OAuth2 Token Issuance

```
Client          ApiGateway       UserService         PostgreSQL (UsersDB)
  |                 |                 |                      |
  | POST /connect/token              |                      |
  |  (username, password)            |                      |
  |---------------->|                 |                      |
  |                 | Route to        |                      |
  |                 | UserService     |                      |
  |                 |---------------->|                      |
  |                 |                 | Validate credentials |
  |                 |                 |--------------------->|
  |                 |                 |<---------------------|
  |                 |                 | Query AspNetUsers    |
  |                 |                 |                      |
  |                 |                 | Generate JWT tokens  |
  |                 |                 | (access + refresh)   |
  |                 |                 |                      |
  |                 |                 | Store tokens         |
  |                 |                 |--------------------->|
  |                 |                 |<---------------------|
  |                 |                 | OpenIddictTokens     |
  |                 |<----------------|
  |<----------------|                 |
  |   200 OK {access_token, refresh_token}
  |                 |                 |                      |
```

### Diagram 2: Avatar Upload with Event-Driven Confirmation

```
Client    ApiGateway  UserService  FileStorageService  MinIO    RabbitMQ   UserService
  |           |            |               |             |         |         (Consumer)
  | POST /api/users/profile/avatar         |             |         |            |
  | (multipart/form-data)                  |             |         |            |
  |---------->|            |               |             |         |            |
  |           | Route      |               |             |         |            |
  |           |----------->|               |             |         |            |
  |           |            | Validate user |             |         |            |
  |           |            | Check file    |             |         |            |
  |           |            |               |             |         |            |
  |           |            | POST /api/files/upload      |         |            |
  |           |            | (file, userId, purpose)     |         |            |
  |           |            |-------------->|             |         |            |
  |           |            |               | Generate    |         |            |
  |           |            |               | ObjectKey   |         |            |
  |           |            |               |             |         |            |
  |           |            |               | PUT object  |         |            |
  |           |            |               |------------>|         |            |
  |           |            |               |<------------|         |            |
  |           |            |               | Stored      |         |            |
  |           |            |               |             |         |            |
  |           |            |               | Save metadata         |            |
  |           |            |               | (FileStorageDB)       |            |
  |           |            |               |             |         |            |
  |           |            |               | Publish event         |            |
  |           |            |               |---------------------->|            |
  |           |            |               | FileUploadedEvent     |            |
  |           |            |<--------------|             |         |            |
  |           |            | 200 OK        |             |         |            |
  |           |            | {fileId, url} |             |         |            |
  |           |<-----------|               |             |         |            |
  |<----------|            |               |             |         |            |
  | 200 OK    |            |               |             |         |            |
  |           |            |               |             |         |            |
  |           |            |               |             |  Consume event      |
  |           |            |               |             |         |----------->|
  |           |            |               |             |         |            |
  |           |            |               |             |         |  Filter:   |
  |           |            |               |             |         | entityType |
  |           |            |               |             |         | =user,     |
  |           |            |               |             |         | purpose=   |
  |           |            |               |             |         | avatar     |
  |           |            |               |             |         |            |
  |           |            |               |             |         |  Update    |
  |           |            |               |             |         |  User      |
  |           |            |               |             |         |  Profile   |
  |           |            |               |             |         | (UsersDB)  |
  |           |            |               |             |         |            |
  |           |            |               |             |         |  ACK       |
  |           |            |               |             |<--------|            |
```

### Diagram 3: Order Payment and Fulfillment

```
Client   ApiGateway OrderService PaymentService Stripe  RabbitMQ FileStorageService MinIO
  |          |          |             |           |         |            |          |
  | POST /api/orders    |             |           |         |            |          |
  | {items: [...]}      |             |           |         |            |          |
  |--------->|          |             |           |         |            |          |
  |          |--------->|             |           |         |            |          |
  |          |          | Create Order            |         |            |          |
  |          |          | (OrderDB)               |         |            |          |
  |          |          |             |           |         |            |          |
  |          |          | POST /api/payments/intents       |            |          |
  |          |          |------------>|           |         |            |          |
  |          |          |             | Create PaymentIntent|            |          |
  |          |          |             |---------->|         |            |          |
  |          |          |             |<----------|         |            |          |
  |          |          |             | (clientSecret)      |            |          |
  |          |          |<------------|           |         |            |          |
  |          |<---------|             |           |         |            |          |
  |<---------|          |             |           |         |            |          |
  | 201 Created {clientSecret}        |           |         |            |          |
  |          |          |             |           |         |            |          |
  | Stripe.confirmPayment(clientSecret)|           |         |            |          |
  |------------------------------------------>|   |         |            |          |
  |                                      <-------|           |            |          |
  | Payment Success                      |       |           |            |          |
  |          |          |             |           |         |            |          |
  |          |          |             | Webhook: payment.succeeded      |          |
  |          |          |             |<----------|         |            |          |
  |          |          |             | Verify signature    |            |          |
  |          |          |             | Update PaymentDB    |            |          |
  |          |          |             |           |         |            |          |
  |          |          |             | Publish PaymentProcessedEvent   |          |
  |          |          |             |-------------------->|            |          |
  |          |          |             |           |         |            |          |
  |          |          | Consume PaymentProcessedEvent    |            |          |
  |          |          |<----------------------------------|            |          |
  |          |          | Update Order status=Paid         |            |          |
  |          |          | (OrderDB)    |           |         |            |          |
  |          |          |             |           |         |            |          |
  |          |          | POST /api/files/create-watermarked|            |          |
  |          |          |------------------------------------>|            |          |
  |          |          |             |           |         |            | Generate |
  |          |          |             |           |         |            | PDF      |
  |          |          |             |           |         |            |--------->|
  |          |          |             |           |         |            |<---------|
  |          |          |             |           |         |            | Store    |
  |          |          |<------------------------------------|          |          |
  |          |          | {deliveryFileId, url}  |           |         |            |
  |          |          | Update Order status=Delivered     |            |          |
  |          |          | Store delivery refs    |           |         |            |
  |          |          |             |           |         |            |          |
```

## DataOwnershipAndConsistency

### Database Ownership per Service

| Service | Database | Key Tables/Entities | Data Scope |
|---------|----------|---------------------|------------|
| **UserService** | UsersDB | AspNetUsers, AspNetRoles, UserProfiles, OpenIddictApplications, OpenIddictTokens, OpenIddictAuthorizations, OpenIddictScopes | User identity, credentials, profiles, OAuth2 tokens, avatar references |
| **FileStorageService** | FileStorageDB | StoredFiles, FileMetadata, AccessPolicies | File metadata, object keys, access control, upload timestamps |
| **LeadService** | LeadDB | Leadsheets, LeadsheetMetadata, Ratings, Reviews | Leadsheet catalog, pricing, licensing, audio preview references |
| **PaymentService** | PaymentDB | Payments, PaymentIntents, Products, Transactions | Payment records, Stripe intent IDs, product catalog, transaction history |
| **OrderService** | OrderDB | Orders, OrderItems, DeliveryFiles | Order records, purchased items, delivery file references, order status |

### Data Isolation Boundaries

**Hard Boundaries** (No Cross-Database Queries):
- Each service accesses only its own database via EF Core `DbContext`
- No foreign keys between services (GUIDs used as correlation IDs)
- No shared schemas or views
- Example: UserService stores AvatarFileId (Guid) but FileStorageService owns actual file metadata

**Reference Data Pattern**:
- Services store correlation IDs to reference data in other services
- Example: OrderService stores `LeadsheetId` (Guid) to reference LeadService data
- Example: FileStorageService stores `OwnerId` (Guid) to reference UserService user
- Denormalization: Services may cache frequently accessed reference data locally

### Consistency Models

**Strong Consistency** (Within Service):
- ACID transactions via Entity Framework Core
- Database constraints (unique indexes, foreign keys within service DB)
- Optimistic concurrency via row versioning (Timestamp/RowVersion columns)

**Eventual Consistency** (Across Services):
- Integration events via RabbitMQ for cross-service data synchronization
- Example: File upload in FileStorageService → Event → UserService updates avatar reference
- Time window: Typically 100ms-2s depending on RabbitMQ throughput and consumer lag
- Idempotent event handlers ensure consistency even with message replays

### Consistency Strategies

**Saga Pattern** (Distributed Transactions):
- Order creation saga:
  1. OrderService creates order (status=Pending)
  2. PaymentService creates payment intent
  3. On payment success: OrderService updates order (status=Paid)
  4. FileStorageService creates delivery files
  5. OrderService updates order (status=Delivered)
- Compensation: If step fails, previous steps compensated (e.g., cancel payment, mark order failed)

**Outbox Pattern** (Reliable Event Publishing):
- Not currently implemented but recommended for production
- Store events in database table within same transaction as domain changes
- Background process polls outbox and publishes to RabbitMQ
- Guarantees at-least-once delivery without distributed transactions

**Read Model Caching**:
- Redis used for frequently accessed read-only data
- Example: User profile cache in UserService (avatar URL, display name)
- Cache invalidation via integration events or TTL
- Cache-aside pattern: Check cache → If miss, query DB → Update cache

### Data Synchronization Examples

**Avatar Update**:
1. FileStorageService writes file metadata to FileStorageDB (transaction committed)
2. FileStorageService publishes `FileUploadedIntegrationEvent` to RabbitMQ
3. UserService consumes event, updates User.AvatarFileId in UsersDB
4. Eventual consistency window: User may see old avatar briefly until event processed

**Order Fulfillment**:
1. PaymentService updates payment status in PaymentDB
2. PaymentService publishes `PaymentProcessedEvent`
3. OrderService consumes event, updates Order.Status in OrderDB
4. If OrderService update fails, event redelivered (idempotent handler checks current status)

### Conflict Resolution

**Optimistic Locking**:
- Entity Framework RowVersion columns detect concurrent updates
- On conflict: DbUpdateConcurrencyException thrown, retry with exponential backoff

**Event Ordering**:
- RabbitMQ does not guarantee order across consumers
- Events include timestamp and sequence number where needed
- Handlers check event timestamp against current state to avoid stale updates

**Duplicate Events**:
- Idempotent handlers: Check if operation already applied before processing
- Example: FileUploadedEvent handler checks if User.AvatarFileId already set to event's fileId

## FailureAndResilienceModel

### HTTP Communication Resilience

**Timeouts**:
- Default timeout: 30 seconds for standard API calls
- Extended timeout: 5 minutes for file upload operations
- Configured per named HttpClient instance

**Retry Policies** (Polly - Optional):
```csharp
// Example: Retry transient errors with exponential backoff
services.AddHttpClient(ServiceNames.PaymentService)
    .AddTransientHttpErrorPolicy(policy => 
        policy.WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            onRetry: (outcome, timespan, retryCount, context) => {
                logger.LogWarning("Retry {RetryCount} after {Delay}ms", retryCount, timespan.TotalMilliseconds);
            }
        )
    );
```

**Circuit Breaker** (Polly - Optional):
- Opens circuit after 5 consecutive failures
- Break duration: 30 seconds
- Half-open state: Test with single request before fully closing
- Prevents cascading failures when downstream service is unavailable

**Fallback Strategies**:
- Graceful degradation: Return cached data or default values
- Example: If FileStorageService unavailable, UserService returns profile without avatar URL
- Example: If PaymentService unavailable, OrderService queues order for later processing

### Message Processing Resilience

**RabbitMQ Connection Management**:
- Automatic reconnection on connection loss
- Connection factory settings:
  - `AutomaticRecoveryEnabled = true`
  - `NetworkRecoveryInterval = 10 seconds`
  - `RequestedHeartbeat = 60 seconds`
- Connection pooling: Single connection per service, multiple channels

**Message Acknowledgment**:
```csharp
try {
    var @event = Deserialize(message);
    await HandleEvent(@event);
    await channel.BasicAckAsync(deliveryTag, multiple: false); // Success
} catch (BusinessLogicException ex) {
    // Business rule violation - don't retry
    logger.LogWarning(ex, "Business logic error, acknowledging to remove from queue");
    await channel.BasicAckAsync(deliveryTag, multiple: false);
} catch (Exception ex) {
    // Infrastructure error - requeue for retry
    logger.LogError(ex, "Infrastructure error, requeuing message");
    await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: true);
}
```

**Dead Letter Queue (DLQ)**:
- Messages that fail repeatedly moved to DLQ after max retries
- Manual intervention required for DLQ messages
- Monitoring alerts on DLQ depth

**Idempotent Event Handlers**:
- Check if event already processed before applying changes
- Example: Check if User.AvatarFileId matches event.FileId before updating
- Safe to replay events after failures

### Database Resilience

**Connection Pooling**:
- EF Core connection pooling: Min 1, Max 100 connections per service
- Connection timeout: 30 seconds
- Retry on transient errors (network issues, deadlocks)

**Transaction Management**:
- Unit of Work pattern: Single transaction per request
- Rollback on any exception within handler
- Optimistic concurrency: RowVersion columns detect conflicts

**Backup and Recovery**:
- PostgreSQL WAL archiving for point-in-time recovery
- Automated daily backups
- Backup retention: 30 days
- RTO (Recovery Time Objective): 4 hours
- RPO (Recovery Point Objective): 1 hour

### Service Health Monitoring

**Health Check Endpoints**:
- `/health`: Basic liveness (service is running)
- `/health/ready`: Readiness (all dependencies available)
- `/health/live`: Kubernetes liveness probe

**Health Check Implementation**:
```csharp
services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddRabbitMQ(rabbitConnectionString, name: "rabbitmq")
    .AddRedis(redisConnectionString, name: "redis")
    .AddCheck<MinioHealthCheck>("minio");
```

**Dependency Health**:
- Database: Test query execution (SELECT 1)
- RabbitMQ: Check connection status
- Redis: PING command
- MinIO: Health endpoint probe

**Startup Dependencies** (Docker Compose):
```yaml
depends_on:
  leadsheet-db:
    condition: service_healthy
  rabbitmq:
    condition: service_healthy
```
- Services wait for infrastructure health before starting
- Prevents startup failures due to missing dependencies

### Failure Scenarios and Responses

**Scenario 1: Database Unavailable**:
- Health check fails (readiness = unhealthy)
- Kubernetes/Docker stops routing traffic to instance
- Application logs error and attempts reconnection
- Automated restart if connection not restored within 5 minutes

**Scenario 2: RabbitMQ Connection Lost**:
- Active consumers disconnect
- Automatic reconnection initiated (10-second interval)
- Messages queue in RabbitMQ until consumers reconnect
- No message loss (persistent messages)

**Scenario 3: MinIO Unavailable**:
- FileStorageService returns 503 Service Unavailable
- Clients retry with exponential backoff
- File upload operations fail, but metadata not persisted (consistency maintained)
- Alert triggered for operations team

**Scenario 4: Service Overload**:
- API Gateway rate limiting kicks in (per client IP or token)
- Circuit breaker opens on downstream service
- 429 Too Many Requests returned to client
- Auto-scaling triggered (if Kubernetes HPA configured)

**Scenario 5: Event Processing Failure**:
- Event handler throws exception
- Message NACK'd and requeued
- Exponential backoff between retries (DLQ after 5 attempts)
- Alert on repeated failures or DLQ depth threshold

### Monitoring and Alerting

**Metrics** (Prometheus):
- Request rate, error rate, latency (RED metrics)
- Circuit breaker state changes
- RabbitMQ queue depth and consumer lag
- Database connection pool utilization

**Alerts** (Alertmanager):
- Service down for >2 minutes
- Error rate >5% for >5 minutes
- Database connection failures
- RabbitMQ DLQ depth >100 messages
- Disk space <10% on any service

## SecurityModel

### Authentication Architecture

**OpenIddict OAuth2/OIDC Server** (UserService):
- Standards-compliant implementation of OAuth2 and OpenID Connect
- Hosted in UserService, accessible via `/connect/*` endpoints
- Database-backed token storage (OpenIddictTokens table in UsersDB)

**Supported OAuth2 Flows**:

1. **Resource Owner Password Credentials** (ROPC):
   - Direct username/password exchange for tokens
   - Used by: First-party mobile apps, CLI tools
   - POST `/connect/token` with `grant_type=password`

2. **Authorization Code with PKCE**:
   - Most secure flow for browser-based apps
   - Used by: Angular SPA
   - Redirect to `/connect/authorize`, callback with code, exchange for tokens

3. **Refresh Token Flow**:
   - Exchange refresh_token for new access_token
   - Used by: All clients to maintain sessions
   - POST `/connect/token` with `grant_type=refresh_token`

4. **Client Credentials Flow**:
   - Service-to-service authentication
   - Used by: Background jobs, internal services
   - POST `/connect/token` with `grant_type=client_credentials`

**Token Format and Contents**:
- Type: JWT (JSON Web Token), not encrypted
- Signing: RSA or ECDSA (development uses ephemeral keys)
- Standard claims: `sub` (user ID), `iss` (issuer), `aud` (audience), `exp` (expiration), `iat` (issued at)
- Custom claims: `role`, `scope`, `email`, `name`
- Expiration: Access token 1 hour, refresh token 14 days (configurable)

### Authorization Model

**Token Validation** (All Services):
```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.Authority = "http://userservice"; // Token issuer
        options.Audience = "userservice_api";
        options.RequireHttpsMetadata = false; // Development only
    });
```

**Authorization Strategies**:

1. **Role-Based Access Control (RBAC)**:
   - Roles stored in AspNetRoles, AspNetUserRoles tables
   - Standard roles: `User`, `Admin`, `Moderator`
   - Enforced via `[Authorize(Roles = "Admin")]` attributes

2. **Scope-Based Authorization**:
   - OAuth2 scopes: `userservice_api`, `files_api`, `payments_api`
   - Required scope checked in JWT claims
   - Example: `[Authorize(Policy = "RequireFilesScope")]`

3. **Resource-Based Authorization**:
   - User can only access/modify their own resources
   - Example: User can only upload avatar for their own profile
   - Implementation: Extract user ID from JWT claims, compare with resource owner

**Authorization Enforcement Pattern**:
```csharp
public async Task<IActionResult> UpdateProfile(Guid userId, UpdateProfileRequest request) {
    var currentUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
    if (currentUserId != userId && !User.IsInRole("Admin")) {
        return Forbid(); // 403 Forbidden
    }
    // Proceed with update
}
```

### Service-to-Service Security

**Pattern 1: Token Propagation**:
- API Gateway forwards client's bearer token to downstream services
- Downstream services validate token and extract user context
- Example: Client → Gateway → UserService (with original token)

**Pattern 2: Service Credentials**:
- Services authenticate to each other using client credentials flow
- Each service has registered OAuth2 client in UserService
- Example: FileStorageService validates user via UserService using service token

**Pattern 3: Internal Trust**:
- Services within Docker network trust each other (no token required)
- Used for: Health checks, internal diagnostics
- Network isolation prevents external access

### Transport Security

**External Traffic** (Client to API Gateway):
- HTTPS with TLS 1.2+ required in production
- Certificate: Let's Encrypt or commercial CA
- Strict Transport Security (HSTS) header enabled

**Internal Traffic** (Service to Service):
- HTTP within Docker network (trusted environment)
- Production: Consider mutual TLS (mTLS) for zero-trust architecture

**OAuth2 Endpoints** (UserService):
- `/connect/*` endpoints support both HTTP (dev) and HTTPS (prod)
- OpenIddict requires HTTPS in production (configurable via `RequireHttpsMetadata`)

### Secrets Management

**Development** (`.env.local`):
```bash
JWT_SECRET_KEY=development_secret_key_min_64_chars
DATABASE_CONNECTION_STRING=Host=localhost;...
STRIPE_SECRET_KEY=sk_test_...
```
- File not committed to repository (in `.gitignore`)
- Loaded via double-indirection pattern

**Docker** (`.env.docker` + Volume Mount):
```yaml
services:
  userservice:
    env_file:
      - .env.docker
    environment:
      - DATABASE_CONNECTION_STRING=${DATABASE_CONNECTION_STRING}
```
- Environment variables injected at runtime

**Kubernetes** (Secrets):
```yaml
apiVersion: v1
kind: Secret
metadata:
  name: userservice-secrets
type: Opaque
data:
  jwt-secret: <base64-encoded>
  db-password: <base64-encoded>
```
- Mounted as files or environment variables
- RBAC controls access to secrets

**Production Best Practices**:
- Azure Key Vault or AWS Secrets Manager for centralized secret storage
- Rotate secrets regularly (JWT keys every 90 days, DB passwords every 180 days)
- Never log secrets (Serilog configured to redact sensitive fields)

### Input Validation and Sanitization

**FluentValidation** (Request DTOs):
```csharp
public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest> {
    public UpdateProfileRequestValidator() {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.DisplayName).MaximumLength(50);
        RuleFor(x => x.Bio).MaximumLength(500);
    }
}
```

**File Upload Validation**:
- Content type whitelist: `image/jpeg`, `image/png`, `application/pdf`, `audio/mpeg`
- File size limits: Avatar 5MB, Leadsheet PDF 10MB, Audio 50MB
- File name sanitization: Remove special characters, limit length
- Virus scanning: Optional integration with ClamAV

**SQL Injection Prevention**:
- Entity Framework Core parameterized queries (default)
- No raw SQL with string concatenation

**XSS Prevention**:
- API returns JSON only (no HTML rendering)
- Angular frontend sanitizes user input automatically

### Audit and Compliance

**Audit Logging**:
- Authentication events: Login success/failure, token issuance, logout
- Authorization failures: 403 Forbidden responses logged with user and resource
- Data changes: User profile updates, file uploads, order creation
- Admin actions: User deletion, role assignment

**Log Storage**:
- Structured logs to Loki (centralized, searchable)
- Retention: 90 days standard, 1 year for authentication/authorization
- Immutable: Write-only, tamper-evident

**GDPR Compliance**:
- User data deletion: Cascade delete user profile, files, orders
- Data export: API endpoint to retrieve all user data in JSON format
- Consent tracking: User agrees to terms during registration

**PCI DSS** (Payment Card Industry):
- PaymentService uses Stripe for card processing (PCI compliant)
- No card data stored in application databases
- PCI scope limited to PaymentService API integration

## KnownLimitations

### Architectural Limitations

**1. Eventual Consistency Complexity**

*Description*:
- Cross-service data synchronization is eventually consistent (not immediate)
- Time window typically 100ms-2s, but can be longer under load
- Example: File upload completes, but user avatar not updated immediately

*Impact*:
- User may see stale data briefly after operations
- Race conditions possible if user performs rapid sequential operations
- Client polling or WebSocket refresh needed to detect updates

*Mitigation*:
- Optimistic UI updates in frontend (show success before backend confirmation)
- Event handlers log processing time for monitoring
- Idempotent handlers prevent duplicate processing if events replayed

**2. No Distributed Transactions**

*Description*:
- No atomic commit across service boundaries
- Example: Payment succeeds but order creation fails → inconsistent state
- Saga pattern used but not all compensating transactions implemented

*Impact*:
- Manual reconciliation required for failed sagas
- Data inconsistencies possible during partial failures
- Financial transactions require careful audit and monitoring

*Mitigation*:
- Implement outbox pattern for critical operations (not currently implemented)
- Monitoring and alerting on saga failures
- Manual reconciliation procedures documented
- Idempotent operations allow safe retries

**3. Single PostgreSQL Cluster**

*Description*:
- All 6 databases on one PostgreSQL container
- Not truly independent despite logical separation
- Cluster failure affects all services simultaneously

*Impact*:
- Single point of failure for all services
- Resource contention possible under high load
- Backup/restore affects all services

*Mitigation*:
- Production recommendation: Separate PostgreSQL instances per service
- Current setup acceptable for development and small deployments
- High availability: PostgreSQL replication (master-slave) configured

**4. RabbitMQ Availability Dependency**

*Description*:
- Event publishing fails silently if RabbitMQ unavailable
- Services continue operating but events not propagated
- Eventual consistency breaks until RabbitMQ restored

*Impact*:
- Data synchronization stops during RabbitMQ downtime
- Events lost if not persisted before publish
- Manual resync required after extended outages

*Mitigation*:
- Services log warnings when RabbitMQ unavailable
- Automatic reconnection on recovery
- Future: Implement outbox pattern for guaranteed delivery
- RabbitMQ clustering for high availability (not configured)

### Operational Limitations

**5. Message Ordering Not Guaranteed**

*Description*:
- RabbitMQ fanout exchanges do not preserve message order
- Multiple consumers may process events out of sequence
- Example: UserProfileUpdated event processed before UserCreated event

*Impact*:
- Event handlers must tolerate out-of-order events
- Timestamp-based conflict resolution needed
- Race conditions in rapid update scenarios

*Mitigation*:
- Event handlers check timestamps before applying updates
- Idempotent operations (check current state before updating)
- Use message priority or single consumer for order-critical operations

**6. File Metadata and Body Consistency**

*Description*:
- File metadata (database) and body (MinIO) in separate systems
- Upload can succeed to MinIO but fail to persist metadata
- Orphaned files in MinIO if metadata insert fails

*Impact*:
- Wasted storage from orphaned files
- Possible file loss if metadata not persisted
- Manual cleanup required

*Mitigation*:
- Cleanup job periodically scans MinIO for orphaned files (not implemented)
- File upload handler retries metadata persistence
- Monitoring alerts on metadata persistence failures

**7. No Global Request Tracing UI**

*Description*:
- Jaeger tracing configured but not consistently used
- Difficult to trace request across all services in UI
- Correlation ID propagation not fully implemented

*Impact*:
- Hard to debug cross-service issues
- Performance bottleneck identification difficult
- Limited visibility into request flow

*Mitigation*:
- Implement correlation ID middleware in all services
- Consistent OpenTelemetry instrumentation
- Jaeger UI for distributed trace visualization

### Scalability Limitations

**8. No Auto-Scaling Configured**

*Description*:
- Docker Compose: Fixed number of instances per service
- Kubernetes HPA (Horizontal Pod Autoscaler) not configured
- Manual scaling required during load spikes

*Impact*:
- Performance degradation under unexpected load
- Resource underutilization during low traffic
- Increased costs from oversized instances

*Mitigation*:
- Production: Configure Kubernetes HPA based on CPU/memory/custom metrics
- Load testing to determine optimal instance counts
- Connection pooling and caching reduce load

**9. Rate Limiting Not Enforced**

*Description*:
- API Gateway configured for rate limiting but not enabled
- No per-user or per-IP rate limits
- Vulnerable to abuse and DoS attacks

*Impact*:
- Single user can overwhelm service with requests
- No cost control for API usage
- Legitimate users affected during abuse

*Mitigation*:
- Enable Ocelot rate limiting in production
- Implement distributed rate limiting with Redis
- Monitor per-user request rates

**10. File Size Limits**

*Description*:
- Application-level file size validation only
- No MinIO quota or storage limits configured
- Large file uploads can exhaust resources

*Impact*:
- Storage exhaustion from large uploads
- Memory issues streaming large files
- Expensive data transfer costs

*Mitigation*:
- Enforce file size limits: Avatar 5MB, Leadsheet 10MB, Audio 50MB
- MinIO bucket quotas in production
- Streaming upload/download (no full file in memory)
- S3 lifecycle policies for cleanup (if using AWS S3)

### Security Limitations

**11. Internal Service Trust**

*Description*:
- Services within Docker network trust each other
- No mTLS or service-to-service authentication required
- Assumes network isolation

*Impact*:
- Compromised service can access all internal endpoints
- No zero-trust architecture
- Lateral movement possible in breach scenario

*Mitigation*:
- Production: Implement mTLS for service-to-service communication
- Service mesh (Istio, Linkerd) for policy enforcement
- Network segmentation and firewall rules

**12. Secrets in Environment Variables**

*Description*:
- Database passwords, API keys in `.env` files
- Environment variables visible to all processes
- Risk of accidental exposure in logs

*Impact*:
- Secrets may leak in error messages or stack traces
- Process memory dumps expose secrets
- Difficult to rotate secrets (requires restart)

*Mitigation*:
- Production: Use Azure Key Vault or AWS Secrets Manager
- Rotate secrets regularly
- Serilog configured to redact sensitive fields
- Runtime secret injection (Kubernetes secrets mounted as files)

### Development and Testing Limitations

**13. Integration Test Coverage**

*Description*:
- Unit tests exist but limited integration test coverage
- End-to-end tests require full infrastructure
- Difficult to test event-driven flows

*Impact*:
- Bugs may reach production undetected
- Regression risk when refactoring
- Manual testing required for complex flows

*Mitigation*:
- Expand integration test suite with Testcontainers
- Contract testing for service boundaries
- Automated E2E tests in CI/CD pipeline

**14. Local Development Complexity**

*Description*:
- Requires Docker Desktop for full stack
- 6 services + 5 infrastructure components
- High resource consumption (8GB+ RAM)

*Impact*:
- Slow startup times (2-3 minutes for full stack)
- Developer laptop performance issues
- Difficult for new developers to onboard

*Mitigation*:
- Profile-based startup (infrastructure only, selective services)
- Mock services for isolated development
- Remote development environment (cloud-based)
