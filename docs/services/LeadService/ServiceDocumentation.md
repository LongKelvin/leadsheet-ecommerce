# LeadService Documentation

## ServiceOverview

LeadService manages the leadsheet catalog, metadata, file associations, pricing, and publishing workflow for the LeadSheet E-commerce platform. It handles the complete lifecycle of leadsheets from draft creation to publication, including file uploads, status management, and public visibility control.

**Technology Stack:**
- ASP.NET Core 9.0
- Entity Framework Core 9.0
- PostgreSQL 15
- MediatR (CQRS)
- FluentValidation
- RabbitMQ (MassTransit for event consumption)

**Running Environment:**
- Development HTTP: `http://localhost:5085`
- Docker: `http://leadservice:5001`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- Leadsheet CRUD operations (Create, Read, Update, Delete)
- Draft workflow management (Draft → Ready → Published)
- File association tracking (main PDF, audio preview, thumbnail)
- Pricing and licensing management
- Genre, key signature, and musician reference data
- LeadSheet status transitions and publishing
- User-owned leadsheet management

### Boundary Rules
- Does NOT store files directly (delegates to FileStorageService)
- Does NOT process payments (delegates to PaymentService)
- Does NOT handle user authentication (delegates to UserService/ApiGateway)
- Owns leadsheet business logic, metadata, and lifecycle only

## Architecture

### CQRS Pattern with MediatR

Commands and Queries organized under `Features/`:

```
Features/
├── LeadSheets/
│   ├── Commands/
│   │   ├── CreateLeadSheet/
│   │   ├── CreateDraftLeadSheet/ (presigned URL workflow)
│   │   ├── CreateLeadSheetWithUpload/ (direct upload)
│   │   ├── UpdateLeadSheet/
│   │   ├── DeleteLeadSheet/
│   │   └── PublishLeadSheet/
│   └── Queries/
│       ├── GetLeadSheets/
│       ├── GetLeadSheet/
│       ├── GetMyLeadSheets/
│       └── GetLeadSheetsWithFilters/
└── ReferenceData/
    └── Queries/
        ├── GetGenres/
        ├── GetMusicalKeys/
        ├── GetMusicians/
        ├── GetTimeSignatures/
        └── GetDifficultyLevels/
```

### Draft Workflow Integration with FileStorageService

```
1. Client → POST /api/leadsheets/draft (CreateDraftLeadSheetCommand)
2. LeadService creates draft leadsheet with Status=Draft
3. LeadService → POST /api/files/leadsheet/presign to FileStorageService
4. Return presigned upload URL to client
5. Client uploads file directly to MinIO using presigned URL
6. Client → POST /api/files/confirm-upload to FileStorageService
7. FileStorageService publishes FileUploadedIntegrationEvent
8. LeadService consumes event and updates leadsheet Status=Ready
9. Client → PATCH /api/leadsheets/{id}/publish
10. LeadService sets Status=Published, Visibility=Public
```

### LeadSheet Status State Machine

```
Draft → Ready → Published
  ↓       ↓        ↓
Inactive (soft delete)
```

**Status Definitions:**
- **Draft**: Leadsheet created, no file uploaded yet
- **Ready**: File uploaded and confirmed, ready for publication
- **Published**: Publicly visible and available for purchase
- **Inactive**: Soft deleted, not visible to users

## ApiEndpoints

### LeadSheet Operations

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/api/leadsheets` | No | List all published leadsheets with pagination |
| GET | `/api/leadsheets/{id}` | No | Get leadsheet by ID (public if published) |
| POST | `/api/leadsheets` | Yes | Create leadsheet (legacy direct method) |
| POST | `/api/leadsheets/draft` | Yes | Create draft leadsheet (presigned URL workflow) |
| POST | `/api/leadsheets/with-upload` | Yes | Create leadsheet with file upload |
| GET | `/api/leadsheets/{id}/files` | Yes | Get files associated with leadsheet |
| PUT | `/api/leadsheets/{id}` | Yes | Update leadsheet metadata |
| DELETE | `/api/leadsheets/{id}` | Yes | Delete leadsheet (soft delete) |
| GET | `/api/leadsheets/my` | Yes | Get current user's leadsheets |
| PATCH | `/api/leadsheets/{id}/publish` | Yes | Toggle publish status |
| PATCH | `/api/leadsheets/{id}/status` | Yes | Transition leadsheet status |

### Reference Data Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/api/genres` | No | List all genres |
| GET | `/api/genres/{id}` | No | Get genre by ID |
| GET | `/api/musical-keys` | No | List all musical keys |
| GET | `/api/musical-keys/{id}` | No | Get musical key by ID |
| GET | `/api/musical-keys/mode/{mode}` | No | List keys by mode (Major/Minor) |
| GET | `/api/musicians` | No | List all musicians |
| GET | `/api/musicians/{id}` | No | Get musician by ID |
| GET | `/api/time-signatures` | No | List all time signatures |
| GET | `/api/time-signatures/{id}` | No | Get time signature by ID |
| GET | `/api/difficulty-levels` | No | List all difficulty levels |

### Health Check

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/health` | No | Service health status |

## CommandsAndQueries

### LeadSheet Commands

#### CreateDraftLeadSheetCommand (Presigned URL Workflow)
```csharp
public class CreateDraftLeadSheetCommand : IRequest<CreateDraftLeadSheetResponse>
{
    public string Title { get; set; }
    public Guid? MusicalKeyId { get; set; }
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public string? Description { get; set; }
    public List<LeadSheetPersonDto> People { get; set; }
    public List<Guid> GenreIds { get; set; }
    public decimal Price { get; set; }
    public LicenseType LicenseType { get; set; }
    
    // File upload preparation
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public long FileSize { get; set; }
}
```

**Validation Rules:**
- Title: Required, max 200 characters
- Price: Must be >= 0
- FileSize: Must be <= 50 MB
- ContentType: Must be application/pdf

**Handler:** `CreateDraftLeadSheetHandler`
- Creates leadsheet entity with Status=Draft
- Saves to database
- Calls FileStorageService to generate presigned upload URL
- Returns leadsheet data + presigned URL
- Does NOT publish events yet (waiting for file upload confirmation)

**Response:**
```csharp
public class CreateDraftLeadSheetResponse
{
    public Guid LeadSheetId { get; set; }
    public string UploadUrl { get; set; }
    public string ObjectKey { get; set; }
    public Guid FileId { get; set; }
    public DateTime ExpiresAt { get; set; }
}
```

#### CreateLeadSheetWithUploadCommand (Direct Upload)
```csharp
public class CreateLeadSheetWithUploadCommand : IRequest<CreateLeadSheetWithUploadResponse>
{
    public string Title { get; set; }
    public Guid? MusicalKeyId { get; set; }
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public string? Description { get; set; }
    public List<LeadSheetPersonDto> People { get; set; }
    public List<Guid> GenreIds { get; set; }
    public decimal Price { get; set; }
    public LicenseType LicenseType { get; set; }
    
    // File upload (multipart)
    public IFormFile MainFile { get; set; }
}
```

**Handler:** `CreateLeadSheetWithUploadHandler`
- Creates leadsheet entity with Status=Draft
- Uploads file to FileStorageService synchronously
- Updates leadsheet Status=Ready when file upload confirms
- Returns leadsheet data

#### UpdateLeadSheetCommand
```csharp
public class UpdateLeadSheetCommand : IRequest<LeadSheetDto>
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public Guid? MusicalKeyId { get; set; }
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public string? Description { get; set; }
    public List<LeadSheetPersonDto> People { get; set; }
    public List<Guid> GenreIds { get; set; }
    public decimal Price { get; set; }
}
```

**Handler:** `UpdateLeadSheetHandler`
- Validates user owns leadsheet
- Updates leadsheet metadata
- Does NOT update files (files managed via FileStorageService)
- Returns updated LeadSheetDto

#### PublishLeadSheetCommand
```csharp
public class PublishLeadSheetCommand : IRequest<LeadSheetDto>
{
    public Guid LeadSheetId { get; set; }
    public bool Publish { get; set; } // true=publish, false=unpublish
}
```

**Handler:** `PublishLeadSheetHandler`
- Validates user owns leadsheet
- Validates leadsheet has Status=Ready (must have file uploaded)
- Sets Status=Published, Visibility=Public if publish=true
- Sets Status=Ready, Visibility=Draft if publish=false
- Returns updated LeadSheetDto

#### DeleteLeadSheetCommand
```csharp
public class DeleteLeadSheetCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}
```

**Handler:** `DeleteLeadSheetHandler`
- Validates user owns leadsheet
- Soft delete: Sets Status=Inactive
- Does NOT delete files from FileStorageService
- Returns success boolean

### LeadSheet Queries

#### GetLeadSheetsWithFiltersQuery
```csharp
public class GetLeadSheetsWithFiltersQuery : IRequest<PaginatedResult<LeadSheetDto>>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchTerm { get; set; }
    public List<Guid>? GenreIds { get; set; }
    public Guid? MusicalKeyId { get; set; }
    public DifficultyLevel? Difficulty { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsFree { get; set; }
}
```

**Handler:** `GetLeadSheetsWithFiltersHandler`
- Queries published leadsheets only (Status=Published, Visibility=Public)
- Applies filters: search, genre, key, difficulty, price range
- Returns paginated results with total count

#### GetMyLeadSheetsQuery
```csharp
public class GetMyLeadSheetsQuery : IRequest<PaginatedResult<LeadSheetDto>>
{
    public Guid UserId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public LeadSheetStatus? Status { get; set; }
}
```

**Handler:** `GetMyLeadSheetsHandler`
- Queries leadsheets owned by user
- Includes all statuses (Draft, Ready, Published, Inactive)
- Returns paginated results

### Reference Data Queries

#### GetGenresQuery
```csharp
public class GetGenresQuery : IRequest<List<GenreDto>>
{
}
```

**Handler:** Returns all genres from reference table

#### GetMusicalKeysQuery
```csharp
public class GetMusicalKeysQuery : IRequest<List<MusicalKeyDto>>
{
}
```

**Handler:** Returns all musical keys (C Major, D Minor, etc.)

## Events

### PublishedEvents

Currently, LeadService does NOT publish domain events to RabbitMQ.

**Known Limitation:** Leadsheet lifecycle events (creation, publication, updates) are not published for inter-service coordination.

### ConsumedEvents

#### FileUploadedIntegrationEvent

Consumed from FileStorageService when leadsheet file upload is confirmed.

**Event Structure:**
```csharp
public class FileUploadedIntegrationEvent
{
    public Guid FileId { get; set; }
    public string ObjectKey { get; set; }
    public Guid OwnerId { get; set; }
    public DateTime UploadedAt { get; set; }
    public string Purpose { get; set; }
    public string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public long FileSize { get; set; }
    public string PublicUrl { get; set; }
}
```

**Handler:** `FileUploadedIntegrationEventHandler`
- Filters events where `EntityType == "leadsheet"` and `Purpose == "main"`
- Updates leadsheet with file references (FileId, ObjectKey, PublicUrl)
- Transitions leadsheet Status from Draft to Ready
- Enables publication after file confirmation

**Consumer:** `FileUploadedEventConsumer` (BackgroundService)
- Listens to RabbitMQ queue: `leadservice.file.uploaded`
- Exchange: `filestorage.events` (Fanout)
- Auto-acknowledgment after successful processing

## DataStorage

### Database: PostgreSQL

**Database Name:** `leadsheet_content`

**Connection String Pattern:**
```
Host={POSTGRES_HOST};Port={POSTGRES_PORT};Database={LEAD_DB_NAME};Username={POSTGRES_USER};Password={POSTGRES_PASSWORD}
```

### Entity Models

#### LeadSheet (Aggregate Root)
```csharp
public class LeadSheet
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public Guid? MusicalKeyId { get; private set; }
    public MusicalKey? MusicalKey { get; private set; }
    public int? Tempo { get; private set; }
    public string? TimeSignature { get; private set; }
    public DifficultyLevel Difficulty { get; private set; }
    public int? DurationSeconds { get; private set; }
    public string? Description { get; private set; }
    public string? ChordProgression { get; private set; }
    public string? Form { get; private set; }
    
    // Relationships
    public IReadOnlyList<LeadSheetPerson> People { get; }
    public IReadOnlyList<LeadSheetGenre> Genres { get; }
    public IReadOnlyList<LeadSheetTag> Tags { get; }
    public IReadOnlyList<LeadSheetFile> Files { get; }
    
    // Related entities
    public LeadSheetPricing? Pricing { get; private set; }
    public LeadSheetStatistics? Statistics { get; private set; }
    public LeadSheetCopyright? Copyright { get; private set; }
    
    // Business properties
    public decimal CurrentPrice { get; }
    public bool IsFree { get; }
    public LicenseType LicenseType { get; private set; }
    public Visibility Visibility { get; private set; }
    public bool IsPublished { get; private set; }
    public LeadSheetStatus Status { get; private set; }
    
    // File URLs (cached from FileStorageService)
    public Guid? MainFileFileId { get; private set; }
    public string? MainFileObjectKey { get; private set; }
    public string? MainFileUrl { get; private set; }
    public Guid? ThumbnailFileId { get; private set; }
    public string? ThumbnailObjectKey { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public Guid? AudioPreviewFileId { get; private set; }
    public string? AudioPreviewObjectKey { get; private set; }
    public string? AudioPreviewUrl { get; private set; }
}
```

#### LeadSheetPerson (Many-to-Many)
```csharp
public class LeadSheetPerson
{
    public Guid LeadSheetId { get; set; }
    public Guid MusicianId { get; set; }
    public PersonRole Role { get; set; } // Composer, Arranger, Lyricist
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}
```

#### LeadSheetGenre (Many-to-Many)
```csharp
public class LeadSheetGenre
{
    public Guid LeadSheetId { get; set; }
    public Guid GenreId { get; set; }
    public bool IsPrimary { get; set; }
}
```

#### LeadSheetPricing
```csharp
public class LeadSheetPricing
{
    public Guid Id { get; set; }
    public Guid LeadSheetId { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsFree { get; set; }
    public bool HasActiveDiscount { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public DateTime? DiscountStartDate { get; set; }
    public DateTime? DiscountEndDate { get; set; }
}
```

### Reference Data Tables
- `Genres`: Jazz, Classical, Pop, Rock, etc.
- `MusicalKeys`: C Major, D Minor, F# Major, etc.
- `Musicians`: Composers, arrangers, lyricists
- `TimeSignatures`: 4/4, 3/4, 6/8, etc.
- `DifficultyLevels`: Beginner, Intermediate, Advanced

### Database Schema

Tables:
- `LeadSheets`: Main leadsheet data
- `LeadSheetPeople`: Leadsheet-to-musician associations
- `LeadSheetGenres`: Leadsheet-to-genre associations
- `LeadSheetTags`: Custom tags for leadsheets
- `LeadSheetFiles`: File associations with FileStorageService
- `LeadSheetPricing`: Pricing and discount data
- `LeadSheetStatistics`: View counts, download counts
- `LeadSheetCopyright`: Copyright and licensing info

## AuthenticationAndAuthorization

### JWT Authentication

**Configuration:**
```csharp
.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134";
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = Environment.GetEnvironmentVariable("OIDC_AUTHORITY"),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
```

### Authorization Rules

- **Public Endpoints**: GET /api/leadsheets, GET /api/leadsheets/{id} (published only)
- **Authenticated Endpoints**: All POST, PUT, PATCH, DELETE operations
- **Owner Validation**: Users can only modify their own leadsheets
- **Admin Override**: Not implemented (no admin roles)

## InterServiceCommunication

### Outbound Calls

#### FileStorageService
- **Endpoint:** `POST /api/files/leadsheet/presign`
- **Purpose:** Generate presigned upload URL for leadsheet files
- **Authentication:** Bearer token forwarded from client

- **Endpoint:** `POST /api/files/upload`
- **Purpose:** Direct file upload (legacy method)
- **Authentication:** Bearer token forwarded from client

**HttpClient Configuration:**
```csharp
services.AddHttpClient("FileStorageService", (sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
    client.Timeout = TimeSpan.FromMinutes(5);
});
```

### Inbound Calls

LeadService receives requests from:
- **ApiGateway**: All client requests routed through gateway
- **OrderService**: Leadsheet data retrieval for order processing
- **PaymentService**: Leadsheet pricing for payment calculation

## ErrorHandlingAndValidation

### Validation Strategy

FluentValidation for all commands:

```csharp
public class CreateDraftLeadSheetValidator : AbstractValidator<CreateDraftLeadSheetCommand>
{
    public CreateDraftLeadSheetValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
        
        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0);
        
        RuleFor(x => x.FileSize)
            .LessThanOrEqualTo(52428800) // 50 MB
            .WithMessage("File size must not exceed 50 MB");
        
        RuleFor(x => x.ContentType)
            .Must(ct => ct == "application/pdf")
            .WithMessage("Only PDF files are allowed");
    }
}
```

### Error Response Format

**Success:**
```json
{
  "id": "guid",
  "title": "Autumn Leaves",
  "composer": "Joseph Kosma",
  "status": "Published",
  "visibility": "Public",
  "mainFileUrl": "https://storage.example.com/..."
}
```

**Failure:**
```json
{
  "error": "Validation failed",
  "details": ["Title is required", "File size exceeds limit"]
}
```

### Common Error Scenarios

| Scenario | HTTP Status | Error Message |
|----------|-------------|---------------|
| Leadsheet not found | 404 | "Leadsheet not found" |
| Unauthorized update | 403 | "User does not own this leadsheet" |
| Invalid status transition | 400 | "Cannot publish draft without file" |
| File too large | 400 | "File size exceeds 50 MB limit" |
| Database error | 500 | "Failed to save leadsheet" |

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `POSTGRES_HOST` | localhost | postgres | PostgreSQL hostname |
| `POSTGRES_PORT` | 5432 | 5432 | PostgreSQL port |
| `POSTGRES_USER` | postgres | postgres | PostgreSQL username |
| `POSTGRES_PASSWORD` | (required) | (required) | PostgreSQL password |
| `LEAD_DB_NAME` | leadsheet_content | leadsheet_content | Database name |
| `RABBITMQ_HOST` | localhost | rabbitmq | RabbitMQ hostname |
| `RABBITMQ_PORT` | 5672 | 5672 | RabbitMQ port |
| `RABBITMQ_USERNAME` | guest | guest | RabbitMQ username |
| `RABBITMQ_PASSWORD` | guest | guest | RabbitMQ password |
| `FILE_STORAGE_HOST` | localhost | filestorage | FileStorageService hostname |
| `FILE_STORAGE_PORT` | 5240 | 5004 | FileStorageService port |
| `OIDC_AUTHORITY` | http://localhost:5134 | http://userservice:5000 | JWT issuer |

### CORS Configuration

**Policy:** `AllowFrontend`

**Allowed Origins:** `http://localhost:4200`, `https://localhost:4200`

**Credentials:** Allowed

### Database Migration

**Development:** Automatic migration on startup
```csharp
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<LeadServiceDbContext>();
    await context.Database.MigrateAsync();
}
```

### Database Seeding

**Configuration:** `AllowSeedDataAtStartUp` in appsettings.json

**Seeder:** `DatabaseSeeder` seeds reference data (genres, keys, musicians)

## KnownLimitations

1. **No Event Publishing**: LeadService does not publish domain events for leadsheet lifecycle changes. Other services cannot react to leadsheet updates.

2. **Synchronous File Upload**: Direct upload method waits for FileStorageService response. If FileStorageService is slow, request times out.

3. **No Search Functionality**: No full-text search for leadsheets. Only exact matches on title/composer.

4. **No File Versioning**: File replacement deletes old versions. No history or rollback capability.

5. **No Preview Generation**: Thumbnails and audio previews are not automatically generated. Must be manually uploaded.

6. **Single Owner Model**: Leadsheets can only have one owner. No collaborative editing or shared ownership.

7. **No Review System**: No ratings or reviews for leadsheets. Statistics tracked but not exposed.

8. **No Copyright Validation**: Copyright information is stored but not validated against external sources.

9. **No Price History**: Price changes are not tracked. Only current price is stored.

10. **Draft Cleanup**: Abandoned drafts (never published) are not automatically deleted. Manual cleanup required.

11. **Reference Data Management**: No API endpoints to add/edit genres, musicians, or keys. Database updates only.

12. **Status Transition Validation**: Limited validation of status transitions. Can transition from any status to any status without business rule enforcement.
