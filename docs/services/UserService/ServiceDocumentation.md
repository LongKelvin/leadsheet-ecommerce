# UserService Documentation

## ServiceOverview

UserService is responsible for user identity management, authentication, and profile operations in the LeadSheet E-commerce platform. Built with ASP.NET Core Identity and OpenIddict, it provides OAuth2/OpenID Connect authentication and user management capabilities.

**Technology Stack:**
- ASP.NET Core 9.0
- ASP.NET Core Identity
- OpenIddict (OAuth2/OpenID Connect Server)
- Entity Framework Core 9.0
- PostgreSQL 15
- MediatR (CQRS)
- FluentValidation

**Running Environment:**
- Development HTTP: `http://localhost:5134`
- Development HTTPS: `https://localhost:5001`
- Docker: `http://userservice:5000` / `https://userservice:5001`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- User registration and authentication
- JWT token issuance and validation
- Password management (change, reset)
- Email confirmation workflow
- External OAuth provider authentication (Google)
- User profile management
- Profile image upload coordination with FileStorageService

### Boundary Rules
- Does NOT store files directly (delegates to FileStorageService)
- Does NOT handle payments (delegates to PaymentService)
- Does NOT manage leadsheet ownership (delegates to LeadService)
- Owns user identity and authentication only

## Architecture

### CQRS Pattern with MediatR

Commands and Queries are organized under `Features/` folder:

```
Features/
├── Auth/
│   ├── Commands/ (RegisterUser, LoginUser, ChangePassword, etc.)
│   ├── Queries/ (GetProviderClientId, GetUserById)
│   ├── Handlers/
│   └── Validators/
└── Users/
    ├── Commands/ (UpdateUserProfile, UpdateUserProfileImage, etc.)
    ├── Queries/ (GetCurrentUserProfile)
    ├── Handlers/
    └── Validators/
```

### Authentication Flow

```
1. Client → POST /api/auth/login (email + password)
2. UserService validates credentials via ASP.NET Identity
3. OpenIddict generates JWT access token and refresh token
4. Response includes access_token, refresh_token, and user data
5. Client includes Authorization: Bearer <access_token> in subsequent requests
6. ApiGateway validates token against UserService authority
```

### Profile Image Upload Flow

```
1. Client → PUT /api/users/{id}/profile-image (multipart/form-data)
2. UserService → POST /api/files/upload to FileStorageService
3. FileStorageService stores file in MinIO
4. FileStorageService publishes FileUploadedEvent to RabbitMQ
5. UserService consumes event and updates profile with file reference
6. Return success message to client
```

## ApiEndpoints

### Authentication Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/api/auth/register` | No | Register new user account |
| POST | `/api/auth/login` | No | Authenticate with email/password |
| POST | `/api/auth/confirm-email` | No | Confirm email with token |
| POST | `/api/auth/request-email-confirmation` | No | Request email confirmation resend |
| POST | `/api/auth/change-password` | Yes | Change password for authenticated user |
| POST | `/api/auth/request-password-reset` | No | Request password reset email |
| POST | `/api/auth/reset-password` | No | Reset password with token |
| GET | `/api/auth/me` | Yes | Get current user profile |
| GET | `/api/auth/client-id/{provider}` | No | Get OAuth client ID for external provider |
| GET | `/api/auth/validate-state` | No | Validate OAuth state parameter |

### User Management Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/api/users/{id}` | Yes | Get user profile by ID |
| PUT | `/api/users/{id}` | Yes | Update user profile |
| PUT | `/api/users/{id}/profile-image` | Yes | Upload profile image (multipart) |

### OAuth/OpenIddict Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/connect/token` | No | OpenIddict token endpoint |
| POST | `/connect/authorize` | No | OpenIddict authorization endpoint |
| POST | `/connect/revoke` | No | Token revocation endpoint |
| GET | `/connect/userinfo` | Yes | OpenIddict userinfo endpoint |

### Health Check Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/health` | No | Service health status |

## CommandsAndQueries

### Authentication Commands

#### RegisterUserCommand
```csharp
public class RegisterUserCommand : IRequest<Result<UserDto>>
{
    public string Email { get; init; }
    public string Password { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public string? PhoneNumber { get; init; }
}
```

**Validation Rules:**
- Email: Required, valid email format, max 320 characters
- Password: Required, min 8 characters, must contain uppercase, lowercase, digit, and special character
- FirstName: Required, max 100 characters
- LastName: Required, max 100 characters

**Handler:** `RegisterUserCommandHandler`
- Creates ApplicationUser via ASP.NET Identity
- Creates UserProfile entity
- Generates email confirmation token
- Returns UserDto with user data

#### LoginUserCommand
```csharp
public class LoginUserCommand : IRequest<Result>
{
    public string Email { get; init; }
    public string Password { get; init; }
    public bool RememberMe { get; init; }
}
```

**Handler:** `LoginUserCommandHandler`
- Validates credentials via SignInManager
- Generates OpenIddict tokens
- Sets authentication cookies
- Returns success result (tokens managed by OpenIddict endpoints)

#### ChangePasswordCommand
```csharp
public class ChangePasswordCommand : IRequest<Result>
{
    public string CurrentPassword { get; init; }
    public string NewPassword { get; init; }
}
```

**Handler:** `ChangePasswordCommandHandler`
- Validates current password
- Changes password via UserManager
- Invalidates existing refresh tokens

#### RequestPasswordResetCommand
```csharp
public class RequestPasswordResetCommand : IRequest<Result>
{
    public string Email { get; init; }
}
```

**Handler:** `RequestPasswordResetCommandHandler`
- Generates password reset token
- Sends email with reset link (email service integration pending)
- Returns success regardless of user existence (security best practice)

#### ResetPasswordCommand
```csharp
public class ResetPasswordCommand : IRequest<Result>
{
    public string Email { get; init; }
    public string Token { get; init; }
    public string NewPassword { get; init; }
}
```

**Handler:** `ResetPasswordCommandHandler`
- Validates reset token
- Resets password via UserManager
- Invalidates reset token after use

#### ConfirmEmailCommand
```csharp
public class ConfirmEmailCommand : IRequest<Result>
{
    public string UserId { get; init; }
    public string Token { get; init; }
}
```

**Handler:** `ConfirmEmailCommandHandler`
- Validates confirmation token
- Sets EmailConfirmed flag
- Returns success/failure result

### User Management Commands

#### UpdateUserProfileCommand
```csharp
public class UpdateUserProfileCommand : IRequest<Result>
{
    public Guid UserId { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public string? Bio { get; init; }
    public string? Website { get; init; }
    public string? PhoneNumber { get; init; }
}
```

**Handler:** `UpdateUserProfileCommandHandler`
- Updates ApplicationUser properties
- Updates UserProfile entity
- Saves changes to database

#### UpdateUserProfileImageCommand
```csharp
public class UpdateUserProfileImageCommand : IRequest<Result<string>>
{
    public Guid UserId { get; init; }
    public IFormFile ImageFile { get; init; }
    public string AuthToken { get; init; }
}
```

**Handler:** `UpdateUserProfileImageCommandHandler`
- Validates user exists
- Calls FileStorageService `/api/files/upload` endpoint
- Returns ObjectKey for file reference
- Waits for FileUploadedEvent to confirm upload

### Queries

#### GetUserByIdQuery
```csharp
public class GetUserByIdQuery : IRequest<Result<UserDto>>
{
    public Guid UserId { get; init; }
}
```

**Handler:** `GetUserByIdQueryHandler`
- Retrieves user from database with profile
- Maps to UserDto
- Returns user data

#### GetCurrentUserProfileQuery
```csharp
public class GetCurrentUserProfileQuery : IRequest<Result<UserProfileDto>>
{
    public Guid UserId { get; init; }
}
```

**Handler:** `GetCurrentUserProfileQueryHandler`
- Retrieves user profile with avatar URL
- Maps to UserProfileDto
- Returns profile data

#### GetProviderClientIdQuery
```csharp
public class GetProviderClientIdQuery : IRequest<Result<string>>
{
    public string Provider { get; init; }
}
```

**Handler:** `GetProviderClientIdQueryHandler`
- Retrieves OAuth client ID from configuration
- Supports: Google
- Returns client ID for frontend OAuth flow

## Events

### PublishedEvents

Currently, UserService does NOT publish domain events to RabbitMQ.

**Known Limitation:** User lifecycle events (registration, profile updates, deactivation) are not published for inter-service coordination.

### ConsumedEvents

#### FileUploadedIntegrationEvent

Consumed from FileStorageService when profile image upload completes.

**Event Structure:**
```csharp
public class FileUploadedIntegrationEvent
{
    public Guid FileId { get; set; }
    public string ObjectKey { get; set; }
    public Guid OwnerId { get; set; } // Maps to UserId
    public DateTime UploadedAt { get; set; }
    public string Purpose { get; set; }
    public string EntityType { get; set; }
    public Guid EntityId { get; set; }
}
```

**Handler:** `FileUploadedIntegrationEventHandler`
- Filters events where `EntityType == "user"` and `Purpose == "avatar"`
- Updates user profile with `AvatarFileId` and `AvatarUrl`
- Confirms avatar upload completion

**Consumer:** `FileUploadedEventConsumer` (BackgroundService)
- Listens to RabbitMQ queue: `userservice.file.uploaded`
- Exchange: `filestorage.events` (Fanout)
- Auto-acknowledgment after successful processing

## DataStorage

### Database: PostgreSQL

**Database Name:** `leadsheet_users`

**Connection String Pattern:**
```
Host={POSTGRES_HOST};Port={POSTGRES_PORT};Database={USER_DB_NAME};Username={POSTGRES_USER};Password={POSTGRES_PASSWORD}
```

### Entity Models

#### ApplicationUser (ASP.NET Identity)
```csharp
public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public UserProfile? Profile { get; set; }
}
```

#### UserProfile
```csharp
public class UserProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? Bio { get; set; }
    public string? Website { get; set; }
    public Guid? AvatarFileId { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ApplicationUser User { get; set; }
}
```

### Database Schema

Tables managed by ASP.NET Identity:
- `AspNetUsers`: User accounts
- `AspNetRoles`: Roles
- `AspNetUserRoles`: User-role assignments
- `AspNetUserClaims`: User claims
- `AspNetUserLogins`: External login providers
- `AspNetUserTokens`: Authentication tokens
- `AspNetRoleClaims`: Role claims

Custom tables:
- `UserProfiles`: Extended user profile data

OpenIddict tables:
- `OpenIddictApplications`: OAuth2 clients
- `OpenIddictAuthorizations`: User authorizations
- `OpenIddictScopes`: OAuth2 scopes
- `OpenIddictTokens`: Issued tokens

## AuthenticationAndAuthorization

### OpenIddict Configuration

**Token Endpoint:** `/connect/token`

**Supported Flows:**
- Password Grant (Resource Owner Password Credentials)
- Authorization Code (for external OAuth providers)
- Refresh Token

**Token Settings:**
- Access Token Lifetime: 1 hour
- Refresh Token Lifetime: 14 days
- Token Format: JWT (self-contained)

**JWT Claims:**
```json
{
  "sub": "user-guid",
  "email": "user@example.com",
  "name": "John Doe",
  "role": "User",
  "iat": 1703001234,
  "exp": 1703004834,
  "iss": "https://localhost:5001",
  "aud": "leadsheet-api"
}
```

### External OAuth Providers

#### Google Authentication

**Configuration:**
```csharp
.AddGoogle(options =>
{
    options.ClientId = configuration["Authentication:Google:ClientId"];
    options.ClientSecret = configuration["Authentication:Google:ClientSecret"];
    options.CallbackPath = "/signin-google";
    options.SaveTokens = true;
})
```

**Flow:**
1. Client initiates Google OAuth at `/api/auth/google`
2. Redirect to Google for authentication
3. Google callback to `/signin-google`
4. UserService creates/links account
5. Issue JWT tokens via OpenIddict

### Authorization Policies

#### SelfOrAdmin Policy
```csharp
.AddPolicy("SelfOrAdmin", policy =>
    policy.RequireAssertion(context =>
        context.User.HasClaim("sub", context.Resource!.ToString()!) ||
        context.User.IsInRole("Admin")))
```

**Usage:** Allows users to access their own resources or admins to access any resource.

## InterServiceCommunication

### Outbound Calls

#### FileStorageService
- **Endpoint:** `POST /api/files/upload`
- **Purpose:** Upload profile images
- **Authentication:** Bearer token forwarded from client
- **Content Type:** `multipart/form-data`

**HttpClient Configuration:**
```csharp
services.AddHttpClient(ServiceNames.FileStorageService, (sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
    client.Timeout = TimeSpan.FromMinutes(5);
});
```

### Inbound Calls

UserService receives requests from:
- **ApiGateway**: All client requests routed through gateway
- **Other Services**: Token validation requests (implicit via shared JWT validation)

## ErrorHandlingAndValidation

### Validation Strategy

All commands use FluentValidation:

```csharp
public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);
        
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"[A-Z]")
            .Matches(@"[a-z]")
            .Matches(@"[0-9]")
            .Matches(@"[\W]");
        
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);
        
        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);
    }
}
```

### Error Response Format

**Success:**
```json
{
  "succeeded": true,
  "data": { /* user or result data */ },
  "message": "Operation completed successfully"
}
```

**Failure:**
```json
{
  "succeeded": false,
  "errors": ["Error message 1", "Error message 2"],
  "message": "Operation failed"
}
```

### Common Error Scenarios

| Scenario | HTTP Status | Error Message |
|----------|-------------|---------------|
| Invalid credentials | 400 | "Invalid email or password" |
| Email already exists | 409 | "User with this email already exists" |
| Invalid token | 400 | "Invalid or expired token" |
| User not found | 404 | "User not found" |
| Unauthorized access | 401/403 | "Unauthorized" or "Forbidden" |
| File upload failure | 500 | "File upload failed" |

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `POSTGRES_HOST` | localhost | postgres | PostgreSQL hostname |
| `POSTGRES_PORT` | 5432 | 5432 | PostgreSQL port |
| `POSTGRES_USER` | postgres | postgres | PostgreSQL username |
| `POSTGRES_PASSWORD` | (required) | (required) | PostgreSQL password |
| `USER_DB_NAME` | leadsheet_users | leadsheet_users | Database name |
| `RABBITMQ_HOST` | localhost | rabbitmq | RabbitMQ hostname |
| `RABBITMQ_PORT` | 5672 | 5672 | RabbitMQ port |
| `RABBITMQ_USERNAME` | guest | guest | RabbitMQ username |
| `RABBITMQ_PASSWORD` | guest | guest | RabbitMQ password |
| `FILE_STORAGE_HOST` | localhost | filestorage | FileStorageService hostname |
| `FILE_STORAGE_PORT` | 5240 | 5004 | FileStorageService port |
| `Authentication:Google:ClientId` | (required) | (required) | Google OAuth client ID |
| `Authentication:Google:ClientSecret` | (required) | (required) | Google OAuth secret |

### CORS Configuration

**Policy:** `AllowAngularApp`

**Allowed Origin:** `http://localhost:4200`

**Credentials:** Allowed (cookies, authorization headers)

## KnownLimitations

1. **No Event Publishing**: UserService does not publish domain events for user lifecycle changes (registration, updates, deactivation). Other services cannot react to user changes.

2. **Synchronous File Upload**: Profile image upload waits for FileStorageService response. If FileStorageService is slow or unavailable, the request times out.

3. **Email Service Not Implemented**: Email confirmation and password reset emails are not sent. Tokens are generated but delivery is pending integration with an email service (SendGrid, AWS SES, etc.).

4. **Single OAuth Provider**: Only Google authentication is configured. Additional providers (Microsoft, Facebook, etc.) are not implemented.

5. **No User Search**: No endpoint to search users by name, email, or other criteria. This limits admin capabilities and user discovery features.

6. **No Role Management API**: Roles can be assigned in the database but there's no API endpoint to manage roles programmatically.

7. **No Account Deletion**: No endpoint to delete user accounts. Users can only be deactivated.

8. **No Audit Logging**: User actions (login, password change, profile updates) are not logged for audit purposes beyond application logs.

9. **Session Configuration Issues**: Session cookies use `SameSite=None` and `Secure=true` for external OAuth, which may not work in local HTTP development.

10. **Token Refresh Not Exposed**: While refresh tokens are generated, there's no documented endpoint for token refresh in the API controllers.
