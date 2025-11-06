# SheetImageService Integration - Next Steps Guide

## 🎯 Current Status

**SheetImageService Implementation**: ✅ **COMPLETE**

- Python service fully implemented
- PDF processing with 7/7 tests passing
- Event-driven architecture ready
- Configuration consistency with .NET services
- API versioning implemented
- Comprehensive documentation created

---

## 📋 Next Steps - Priority Order

### **Phase 1: Docker Integration** (IMMEDIATE - Required for Testing)

#### Step 1.1: Add SheetImageService to docker-compose.yaml

**File**: `devops/docker-compose.yaml`

**Add this service definition**:

```yaml
  sheetimageservice:
    profiles: ["sheetimage", "all"]
    container_name: sheetimageservice
    build:
      context: ../src/backend/SheetImageService
      dockerfile: Dockerfile
    ports:
      - "8080:8080"
    env_file:
      - .env.docker
    depends_on:
      rabbitmq:
        condition: service_healthy
      minio:
        condition: service_healthy
    environment:
      - ASPNETCORE_ENVIRONMENT=Docker
      - DOTNET_RUNNING_IN_CONTAINER=true
      - RABBITMQ_HOST=rabbitmq
      - RABBITMQ_PORT=5672
      - RABBITMQ_USER=${RABBITMQ_USER}
      - RABBITMQ_PASS=${RABBITMQ_PASS}
      - MINIO_ENDPOINT=minio:9000
      - MINIO_ACCESS_KEY=${MINIO_ROOT_USER}
      - MINIO_SECRET_KEY=${MINIO_ROOT_PASSWORD}
      - MINIO_BUCKET_NAME=${FILE_STORAGE_BUCKET}
      - LOG_LEVEL=Info
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/api/v1/health"]
      interval: 30s
      timeout: 10s
      retries: 3
      start_period: 60s
    restart: unless-stopped
    networks:
      - leadsheet-network
```

**Action**: Add to `docker-compose.yaml` after `filestorageservice` definition

---

#### Step 1.2: Update devops/.env.docker

**File**: `devops/.env.docker`

**Add SheetImageService variables** (if not present):

```bash
# SheetImageService
SHEETIMAGE_PORT=8080
```

---

#### Step 1.3: Test Docker Build

```bash
# Build SheetImageService image
cd src/backend/SheetImageService
docker build -t leadsheet/sheetimageservice:latest .

# Verify image created
docker images | grep sheetimageservice
```

**Expected Output**:
```
leadsheet/sheetimageservice   latest   abc123def456   2 minutes ago   450MB
```

---

#### Step 1.4: Start SheetImageService

```bash
# Start infrastructure + SheetImageService
docker-compose -f devops/docker-compose.yaml --profile infrastructure --profile sheetimage up -d

# Verify service running
docker ps | grep sheetimageservice

# Check logs
docker logs -f sheetimageservice
```

**Expected Logs**:
```
Environment: Docker
Successfully loaded: /app/devops/.env.docker
Starting leadsheet consumer...
Connecting to RabbitMQ: rabbitmq:5672
Successfully connected to RabbitMQ
Health check listening on: 0.0.0.0:8080
```

---

#### Step 1.5: Verify Health Endpoints

```bash
# Health check
curl http://localhost:8080/api/v1/health

# Expected response
{
  "status": "healthy",
  "timestamp": "2025-01-15T10:30:00Z",
  "checks": {
    "rabbitmq_consumer": "connected",
    "rabbitmq_publisher": "connected",
    "minio_storage": "accessible"
  }
}

# Readiness check
curl http://localhost:8080/api/v1/ready

# Metrics
curl http://localhost:8080/api/v1/metrics
```

---

### **Phase 2: RabbitMQ Configuration** (CRITICAL - Event Integration)

#### Step 2.1: Verify Exchange Configuration

**Access RabbitMQ Management UI**: http://localhost:15672 (guest/guest)

**Verify these exchanges exist**:

| Exchange | Type | Durable | Producer |
|----------|------|---------|----------|
| `filestorage.events` | fanout | true | FileStorageService |
| `sheetimage.events` | fanout | true | SheetImageService |

**If missing**, they will be auto-created when services start.

---

#### Step 2.2: Verify Queue Binding

**Check queue**: `sheetimageservice.file.uploaded`

**Expected binding**:
```
Exchange: filestorage.events
Routing Key: (empty for fanout)
```

**Manual verification** (in RabbitMQ UI):
1. Go to "Queues" tab
2. Find `sheetimageservice.file.uploaded`
3. Check "Bindings" section
4. Should show binding to `filestorage.events`

---

#### Step 2.3: Test Event Flow

**Publish test event** (from RabbitMQ UI):

1. Go to "Exchanges" → `filestorage.events`
2. Click "Publish message"
3. Paste this payload:

```json
{
  "eventId": "550e8400-e29b-41d4-a716-446655440000",
  "occurredAt": "2025-01-15T10:30:00Z",
  "eventType": "FileUploadedIntegrationEvent",
  "fileId": "f6g7h8i9-j0k1-2345-fgh2-456789012345",
  "objectKey": "leadsheets/550e8400-e29b-41d4-a716-446655440000/main/test.pdf",
  "fileName": "test_leadsheet.pdf",
  "contentType": "application/pdf",
  "fileSize": 1024000,
  "ownerId": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
  "uploadedAt": "2025-01-15T10:30:00Z",
  "purpose": "main",
  "entityType": "leadsheets",
  "entityId": "550e8400-e29b-41d4-a716-446655440000",
  "storageProvider": "MinIO"
}
```

4. Click "Publish message"
5. Check SheetImageService logs:

```bash
docker logs sheetimageservice
```

**Expected Logs**:
```
INFO: Received FileUploadedIntegrationEvent
INFO: Event should be processed: True
INFO: Processing leadsheet: 550e8400-e29b-41d4-a716-446655440000
INFO: Downloading file from MinIO: leadsheets/.../main/test.pdf
```

---

### **Phase 3: LeadService Integration** (NEXT - Event Consumer)

#### Step 3.1: Create Event Model in LeadService

**File**: `LeadService.Application/Events/SheetPreviewGeneratedEvent.cs`

```csharp
namespace LeadService.Application.Events;

public record SheetPreviewGeneratedEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public string EventType { get; init; } = "SheetPreviewGeneratedEvent";
    
    public Guid LeadsheetId { get; init; }
    
    public Guid? ThumbnailFileId { get; init; }
    public string? ThumbnailObjectKey { get; init; }
    public string? ThumbnailUrl { get; init; }
    
    public Dictionary<string, string> PreviewUrls { get; init; } = new();
    
    public DateTime ProcessedAt { get; init; }
    public int ProcessingDurationMs { get; init; }
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public int PageCount { get; init; }
}
```

---

#### Step 3.2: Create Event Consumer in LeadService

**File**: `LeadService.Application/Events/Handlers/SheetPreviewGeneratedEventHandler.cs`

```csharp
namespace LeadService.Application.Events.Handlers;

public class SheetPreviewGeneratedEventHandler : INotificationHandler<SheetPreviewGeneratedEvent>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILogger<SheetPreviewGeneratedEventHandler> _logger;

    public SheetPreviewGeneratedEventHandler(
        ILeadSheetRepository repository,
        ILogger<SheetPreviewGeneratedEventHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(SheetPreviewGeneratedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}", 
            notification.LeadsheetId);

        try
        {
            var leadsheet = await _repository.GetByIdAsync(notification.LeadsheetId, cancellationToken);
            
            if (leadsheet == null)
            {
                _logger.LogWarning("Leadsheet {LeadsheetId} not found", notification.LeadsheetId);
                return;
            }

            if (notification.Success)
            {
                // Update leadsheet with thumbnail information
                leadsheet.SetThumbnail(
                    notification.ThumbnailFileId,
                    notification.ThumbnailObjectKey,
                    notification.ThumbnailUrl);
                
                leadsheet.SetPageCount(notification.PageCount);
                
                await _repository.UpdateAsync(leadsheet, cancellationToken);
                
                _logger.LogInformation(
                    "Updated leadsheet {LeadsheetId} with thumbnail information", 
                    notification.LeadsheetId);
            }
            else
            {
                _logger.LogError(
                    "PDF processing failed for leadsheet {LeadsheetId}: {Error}",
                    notification.LeadsheetId,
                    notification.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error handling SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}", 
                notification.LeadsheetId);
            throw;
        }
    }
}
```

---

#### Step 3.3: Create RabbitMQ Consumer in LeadService

**File**: `LeadService.Infrastructure/Messaging/SheetImageEventConsumer.cs`

```csharp
namespace LeadService.Infrastructure.Messaging;

public class SheetImageEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SheetImageEventConsumer> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public SheetImageEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<SheetImageEventConsumer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting SheetImage event consumer...");

        var factory = new ConnectionFactory
        {
            HostName = "rabbitmq", // Or from configuration
            Port = 5672,
            UserName = "leadsheet_rabbit",
            Password = "admin@123"
        };

        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();

        await _channel.ExchangeDeclareAsync("sheetimage.events", ExchangeType.Fanout, durable: true);
        
        var queue = await _channel.QueueDeclareAsync(
            "leadservice.preview.generated",
            durable: true,
            exclusive: false,
            autoDelete: false);

        await _channel.QueueBindAsync(queue.QueueName, "sheetimage.events", routingKey: "");

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                
                var @event = JsonSerializer.Deserialize<SheetPreviewGeneratedEvent>(message);
                
                using var scope = _serviceProvider.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                
                await mediator.Publish(@event);
                
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing SheetPreviewGeneratedEvent");
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await _channel.BasicConsumeAsync(queue.QueueName, autoAck: false, consumer: consumer);
        
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
```

---

#### Step 3.4: Register Consumer in LeadService

**File**: `LeadService.Api/Program.cs`

```csharp
// Add event consumer
builder.Services.AddHostedService<SheetImageEventConsumer>();
```

---

#### Step 3.5: Update LeadSheet Entity

**File**: `LeadService.Domain/Entities/LeadSheet.cs`

```csharp
public class LeadSheet
{
    // Existing properties...
    
    public Guid? ThumbnailFileId { get; private set; }
    public string? ThumbnailObjectKey { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public int PageCount { get; private set; }
    
    public void SetThumbnail(Guid? fileId, string? objectKey, string? url)
    {
        ThumbnailFileId = fileId;
        ThumbnailObjectKey = objectKey;
        ThumbnailUrl = url;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void SetPageCount(int count)
    {
        if (count < 0)
            throw new ArgumentException("Page count cannot be negative", nameof(count));
        
        PageCount = count;
        UpdatedAt = DateTime.UtcNow;
    }
}
```

---

#### Step 3.6: Create Database Migration

```bash
cd src/backend/LeadService
dotnet ef migrations add AddLeadSheetThumbnail -p LeadService.Infrastructure -s LeadService.Api
dotnet ef database update -p LeadService.Infrastructure -s LeadService.Api
```

---

### **Phase 4: End-to-End Testing** (VALIDATION)

#### Step 4.1: Test Complete Workflow

**Scenario**: Upload leadsheet PDF → Generate thumbnails → Update leadsheet

**Steps**:

1. **Start all services**:
```bash
docker-compose -f devops/docker-compose.yaml --profile all up -d
```

2. **Upload a test PDF via FileStorageService**:
```bash
curl -X POST http://localhost:5240/api/files/upload \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -F "file=@test_leadsheet.pdf" \
  -F "userId=01982c52-1b5b-7640-b2a3-bc85df45e9ff" \
  -F "purpose=main" \
  -F "entityType=leadsheets" \
  -F "entityId=550e8400-e29b-41d4-a716-446655440000"
```

3. **Monitor SheetImageService logs**:
```bash
docker logs -f sheetimageservice
```

**Expected**:
```
INFO: Received FileUploadedIntegrationEvent
INFO: Processing leadsheet: 550e8400-e29b-41d4-a716-446655440000
INFO: Downloaded PDF: 4 pages
INFO: Generated thumbnail: thumb_page_1.png
INFO: Uploaded thumbnail to MinIO
INFO: Published SheetPreviewGeneratedEvent
```

4. **Monitor LeadService logs**:
```bash
docker logs -f leadservice
```

**Expected**:
```
INFO: Processing SheetPreviewGeneratedEvent for leadsheet 550e8400-e29b-41d4-a716-446655440000
INFO: Updated leadsheet with thumbnail information
```

5. **Verify in database**:
```sql
SELECT id, title, thumbnail_url, page_count 
FROM leadsheets 
WHERE id = '550e8400-e29b-41d4-a716-446655440000';
```

**Expected Result**:
```
thumbnail_url: https://minio.../leadsheets/.../thumbnails/thumb.png
page_count: 4
```

---

#### Step 4.2: Verify in MinIO

**Access MinIO Console**: http://localhost:9001 (minioadmin/minioadmin)

**Expected structure**:
```
leadsheet-files/
└── leadsheets/
    └── 550e8400-e29b-41d4-a716-446655440000/
        ├── main/
        │   └── test_leadsheet.pdf
        └── thumbnails/
            ├── thumb_page_1.png
            ├── page_1.png
            └── page_2.png
```

---

### **Phase 5: Frontend Integration** (USER-FACING)

#### Step 5.1: Update Leadsheet Model in Frontend

**File**: `frontend/LeadSheetFrontend/src/app/models/leadsheet.model.ts`

```typescript
export interface LeadSheet {
  id: string;
  title: string;
  composer: string;
  // ... existing fields
  
  thumbnailUrl?: string;
  pageCount?: number;
  previewUrls?: { [key: string]: string };
}
```

---

#### Step 5.2: Display Thumbnails in Leadsheet List

**File**: `frontend/LeadSheetFrontend/src/app/components/leadsheet-list/leadsheet-list.component.html`

```html
<div class="leadsheet-card" *ngFor="let sheet of leadsheets">
  <img 
    *ngIf="sheet.thumbnailUrl" 
    [src]="sheet.thumbnailUrl" 
    [alt]="sheet.title + ' thumbnail'"
    class="leadsheet-thumbnail"
  />
  <div class="leadsheet-details">
    <h3>{{ sheet.title }}</h3>
    <p>{{ sheet.composer }}</p>
    <span class="page-count" *ngIf="sheet.pageCount">
      {{ sheet.pageCount }} pages
    </span>
  </div>
</div>
```

---

#### Step 5.3: Add Thumbnail Preview in Detail View

**File**: `frontend/LeadSheetFrontend/src/app/components/leadsheet-detail/leadsheet-detail.component.html`

```html
<div class="leadsheet-preview">
  <h2>Preview</h2>
  <div class="preview-thumbnails">
    <img 
      *ngFor="let preview of getPreviewPages()" 
      [src]="preview.url" 
      [alt]="'Page ' + preview.page"
      class="preview-image"
    />
  </div>
</div>
```

**Component**:
```typescript
getPreviewPages(): { page: number, url: string }[] {
  if (!this.leadsheet.previewUrls) return [];
  
  return Object.entries(this.leadsheet.previewUrls)
    .map(([key, url]) => ({
      page: parseInt(key.replace('page_', '')),
      url
    }))
    .sort((a, b) => a.page - b.page);
}
```

---

### **Phase 6: Production Deployment** (FINAL)

#### Step 6.1: Create Production Environment File

**File**: `devops/.env.production`

```bash
# DO NOT COMMIT TO SOURCE CONTROL
# Store in Kubernetes Secrets or secure vault

# RabbitMQ Production
RABBITMQ_HOST=rabbitmq-prod.cluster.local
RABBITMQ_PORT=5672
RABBITMQ_USER=prod_rabbit_user
RABBITMQ_PASS=SECURE_PRODUCTION_PASSWORD

# MinIO Production
MINIO_ENDPOINT=minio-prod.cluster.local:9000
MINIO_ACCESS_KEY=PRODUCTION_ACCESS_KEY
MINIO_SECRET_KEY=PRODUCTION_SECRET_KEY
MINIO_BUCKET_NAME=leadsheet-files-production

# Logging
LOG_LEVEL=Warning
```

---

#### Step 6.2: Create Kubernetes Secret

```bash
kubectl create secret generic sheetimage-env \
  --from-env-file=devops/.env.production \
  -n leadsheet-prod
```

---

#### Step 6.3: Deploy to Kubernetes

```bash
kubectl apply -f k8s/services/sheetimageservice/deployment.yaml
kubectl apply -f k8s/services/sheetimageservice/service.yaml
kubectl apply -f k8s/services/sheetimageservice/hpa.yaml
```

---

#### Step 6.4: Verify Production Deployment

```bash
# Check pod status
kubectl get pods -n leadsheet-prod -l app=sheetimageservice

# Check logs
kubectl logs -f deployment/sheetimageservice -n leadsheet-prod

# Check health
kubectl exec -it deployment/sheetimageservice -n leadsheet-prod -- \
  curl http://localhost:8080/api/v1/health
```

---

## 📊 Checklist Summary

### ✅ **Completed**
- [x] SheetImageService implementation
- [x] PDF processing (7/7 tests passing)
- [x] Configuration consistency
- [x] API versioning
- [x] Documentation

### ⏳ **Next Steps (In Order)**

#### **Immediate (This Week)**
- [ ] Add SheetImageService to docker-compose.yaml
- [ ] Test Docker build and startup
- [ ] Verify RabbitMQ integration
- [ ] Test event flow with manual event

#### **Short-term (Next Week)**
- [ ] Implement SheetPreviewGeneratedEvent consumer in LeadService
- [ ] Add thumbnail fields to LeadSheet entity
- [ ] Create database migration
- [ ] Test end-to-end workflow
- [ ] Verify MinIO storage structure

#### **Medium-term (Next 2 Weeks)**
- [ ] Frontend integration (display thumbnails)
- [ ] Staging environment deployment
- [ ] Load testing
- [ ] Performance optimization

#### **Long-term (Next Month)**
- [ ] Production deployment
- [ ] Monitoring and alerting setup
- [ ] Advanced features (watermarking, etc.)
- [ ] Documentation updates

---

## 🎯 Success Criteria

**Phase 1 Complete** when:
- SheetImageService runs in Docker
- Health endpoints respond correctly
- RabbitMQ connection established

**Phase 2 Complete** when:
- LeadService consumes events
- Thumbnails stored in MinIO
- Database updated with thumbnail URLs

**Phase 3 Complete** when:
- Users see thumbnails in frontend
- End-to-end workflow tested
- Production ready

---

## 📞 Support and Resources

- **Implementation Analysis**: [IMPLEMENTATION_ANALYSIS.md](./IMPLEMENTATION_ANALYSIS.md)
- **Environment Configuration**: [ENVIRONMENT_CONFIGURATION.md](../../../SheetImageService/docs/ENVIRONMENT_CONFIGURATION.md)
- **Event-Driven Architecture**: [Event-Driven-Architecture.md](../../../../docs/integration/Event-Driven-Architecture.md)
- **Coding Instructions**: [copilot-instructions.md](../../../../.github/copilot-instructions.md)

**Questions? Issues?** Check troubleshooting section in IMPLEMENTATION_ANALYSIS.md
