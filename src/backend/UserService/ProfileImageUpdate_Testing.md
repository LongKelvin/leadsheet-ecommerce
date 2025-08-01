# UserService Profile Image Update Test

## Test the complete workflow

### 1. Start Required Services

Start infrastructure services:
```bash
cd devops
docker-compose --profile infrastructure up -d
```

Start UserService locally:
```bash
cd src/backend/UserService
dotnet run --project UserService.Api
```

Start FileStorageService locally:
```bash
cd src/backend/FileStorageService
dotnet run --project FileStorageService.Api
```

### 2. Get JWT Token

First, login to get a JWT token:

```http
POST https://localhost:5134/api/auth/login
Content-Type: application/json

{
  "email": "test@example.com",
  "password": "Test123!"
}
```

Expected response:
```json
{
  "token": "eyJ...",
  "user": {
    "id": "...",
    "email": "test@example.com"
  }
}
```

### 3. Test Profile Image Upload

Upload a profile image:

```http
POST https://localhost:5134/api/users/profile/image
Authorization: Bearer eyJ...
Content-Type: multipart/form-data

--boundary123
Content-Disposition: form-data; name="file"; filename="avatar.jpg"
Content-Type: image/jpeg

[Binary image data]
--boundary123--
```

Expected workflow:
1. ✅ UserService validates JWT token and user
2. ✅ UserService calls FileStorageService with business context
3. ✅ FileStorageService uploads file to MinIO with path: `users/{userId}/avatar/{fileId}.jpg`
4. ✅ FileStorageService publishes `FileUploadedIntegrationEvent` to RabbitMQ
5. ✅ UserService consumes event via `FileUploadedEventConsumer`
6. ✅ UserService processes event via `FileUploadedIntegrationEventHandler`
7. ✅ UserService updates user profile with confirmed avatar URL
8. ✅ UserService publishes `UserProfileImageUpdatedEvent` for other services

Expected response:
```json
{
  "success": true,
  "data": "https://localhost:5240/api/files/download/{fileId}",
  "message": "Profile image uploaded successfully"
}
```

### 4. Check Logs

UserService logs should show:
```
[INFO] Avatar upload initiated for user {UserId}, awaiting confirmation
[INFO] FileUploadedEventConsumer started and listening for user file events
[INFO] Successfully processed user file upload event for file {FileId} with purpose avatar
[INFO] User {UserId} avatar confirmed and updated to users/{userId}/avatar/{fileId}.jpg
```

FileStorageService logs should show:
```
[INFO] File uploaded successfully with ID {FileId} and key users/{userId}/avatar/{fileId}.jpg
[INFO] Published FileUploadedEvent for file {FileId} with business context EntityType=user, Purpose=avatar
```

### 5. Verify File Storage

Check MinIO web UI at http://localhost:9001 (admin/password123):
- Bucket: `leadsheet-files`
- Object path: `users/{userId}/avatar/{fileId}.jpg`

### 6. Verify Database

Check PostgreSQL for user profile update:
```sql
SELECT id, email, avatar_key, pending_avatar_key FROM users WHERE id = '{userId}';
```

Expected result:
- `avatar_key`: `users/{userId}/avatar/{fileId}.jpg`
- `pending_avatar_key`: `NULL` (cleared after confirmation)

## Troubleshooting

### RabbitMQ Connection Issues
Check RabbitMQ is running:
```bash
docker ps | grep rabbitmq
```

Access RabbitMQ management: http://localhost:15672 (admin/admin@123)

### FileStorageService Communication Issues
Check service discovery configuration in `appsettings.Development.json`:
```json
{
  "FileStorageService": {
    "BaseUrl": "https://localhost:5240",
    "ServiceToken": "dev-service-token-123"
  }
}
```

### Event Processing Issues
Check that the event consumer is filtering correctly:
- Only processes events where `EntityType = "user"` and `Purpose = "avatar"`
- Other file uploads (leadsheets, products) should be ignored

## Architecture Verification

✅ **Clean Architecture**: API → Application → Domain → Infrastructure layers
✅ **CQRS**: Separate `UpdateUserProfileImageCommand` and handler
✅ **Event-Driven**: RabbitMQ integration between services
✅ **Service Discovery**: HttpClient factory with configuration
✅ **Double-Indirection Config**: Supports both direct values and env key references
✅ **Domain Boundaries**: User-specific file handling with proper filtering
✅ **Business Context**: File uploads include EntityType, EntityId, Purpose
✅ **Error Handling**: Comprehensive logging and retry mechanisms
