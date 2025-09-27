# UserService Implementation Guide

Comprehensive implementation guide for the UserService in the LeadSheet E-commerce platform.

## 📋 **Overview**

UserService manages user identity, authentication, authorization, and profile operations following Clean Architecture + CQRS + DDD patterns with OpenIddict OAuth2 integration.

## 🏗️ **Service Architecture**

```
UserService/
├── UserService.Api/           # Presentation Layer
├── UserService.Application/   # Application Layer (CQRS)
├── UserService.Domain/        # Domain Layer (DDD)
├── UserService.Infrastructure/# Infrastructure Layer
├── UserService.Contracts/     # Shared Contracts
└── UserService.Tests/         # Unit & Integration Tests
```

## 🔧 **Domain Model**

### **User Aggregate Root**
```csharp
// UserService.Domain/Entities/User.cs
public class User : AggregateRoot<UserId>
{
    public Email Email { get; private set; }
    public PasswordHash PasswordHash { get; private set; }
    public PersonalInfo PersonalInfo { get; private set; }
    public UserProfile Profile { get; private set; }
    public UserSettings Settings { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private User() { } // EF Constructor

    public User(Email email, PasswordHash passwordHash, PersonalInfo personalInfo)
    {
        Id = UserId.New();
        Email = email;
        PasswordHash = passwordHash;
        PersonalInfo = personalInfo;
        Profile = UserProfile.Empty();
        Settings = UserSettings.Default();
        EmailConfirmed = false;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserRegisteredEvent(Id, Email, PersonalInfo.FirstName, PersonalInfo.LastName));
    }

    public void UpdateProfile(UserProfile newProfile)
    {
        var previousProfile = Profile;
        Profile = newProfile;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserProfileUpdatedEvent(Id, Email, newProfile, GetChangedFields(previousProfile, newProfile)));
    }

    public void UpdateAvatar(FileId? avatarFileId, string? avatarUrl)
    {
        var previousAvatarFileId = Profile.AvatarFileId;
        Profile = Profile.WithAvatar(avatarFileId, avatarUrl);
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserAvatarUpdatedEvent(Id, Email, avatarFileId, avatarUrl, previousAvatarFileId));
    }

    public void ChangePassword(PasswordHash newPasswordHash, string changeReason = "user_request")
    {
        PasswordHash = newPasswordHash;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserPasswordChangedEvent(Id, Email, DateTime.UtcNow, changeReason));
    }

    public void ConfirmEmail()
    {
        if (EmailConfirmed) return;

        EmailConfirmed = true;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserEmailConfirmedEvent(Id, Email));
    }

    public void Deactivate(string reason, UserId? deactivatedBy = null)
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new UserDeactivatedEvent(Id, Email, reason, deactivatedBy, DateTime.UtcNow));
    }
}
```

### **Value Objects**
```csharp
// UserService.Domain/ValueObjects/Email.cs
public record Email
{
    public string Value { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email cannot be empty", nameof(value));

        if (!IsValidEmail(value))
            throw new ArgumentException("Invalid email format", nameof(value));

        Value = value.ToLowerInvariant().Trim();
    }

    private static bool IsValidEmail(string email)
    {
        return MailAddress.TryCreate(email, out _);
    }

    public static implicit operator string(Email email) => email.Value;
    public static implicit operator Email(string email) => new(email);
}

// UserService.Domain/ValueObjects/PersonalInfo.cs
public record PersonalInfo(string FirstName, string LastName)
{
    public string FullName => $"{FirstName} {LastName}";

    public PersonalInfo(string firstName, string lastName) : this()
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name cannot be empty", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }
}

// UserService.Domain/ValueObjects/UserProfile.cs
public record UserProfile(
    string? Bio,
    string? Website,
    FileId? AvatarFileId,
    string? AvatarUrl)
{
    public static UserProfile Empty() => new(null, null, null, null);

    public UserProfile WithAvatar(FileId? fileId, string? url) =>
        this with { AvatarFileId = fileId, AvatarUrl = url };

    public UserProfile WithBio(string? bio) =>
        this with { Bio = bio?.Trim() };

    public UserProfile WithWebsite(string? website) =>
        this with { Website = website?.Trim() };
}
```

## 🎯 **CQRS Implementation**

### **Commands**

#### **Register User Command**
```csharp
// UserService.Application/Features/Auth/Register/RegisterUserCommand.cs
public record RegisterUserCommand : IRequest<Result<UserResponseDto>>
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public bool AcceptTerms { get; init; }
}

// Handler
public class RegisterUserHandler : IRequestHandler<RegisterUserCommand, Result<UserResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly ILogger<RegisterUserHandler> _logger;

    public async Task<Result<UserResponseDto>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        using var _ = _logger.BeginScope(new Dictionary<string, object>
        {
            ["Email"] = request.Email,
            ["FirstName"] = request.FirstName,
            ["LastName"] = request.LastName
        });

        _logger.LogInformation("Starting user registration for {Email}", request.Email);

        try
        {
            // Check if user already exists
            var existingUser = await _userRepository.GetByEmailAsync(new Email(request.Email), cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration attempt with existing email {Email}", request.Email);
                return Result<UserResponseDto>.Failure("User with this email already exists");
            }

            // Create new user
            var email = new Email(request.Email);
            var passwordHash = _passwordHasher.HashPassword(request.Password);
            var personalInfo = new PersonalInfo(request.FirstName, request.LastName);

            var user = new User(email, passwordHash, personalInfo);

            // Save user
            await _userRepository.SaveAsync(user, cancellationToken);

            // Send welcome email
            await _emailService.SendWelcomeEmailAsync(user.Email, user.PersonalInfo.FirstName, cancellationToken);

            _logger.LogInformation("User registration completed successfully for {Email}. UserId: {UserId}",
                request.Email, user.Id);

            // Record metrics
            MetricsCollector.UserRegistrations.WithLabels("web").Inc();

            return Result<UserResponseDto>.Success(UserMapper.ToResponseDto(user),
                "Registration successful. Please check your email to confirm your account.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "User registration failed for {Email}", request.Email);
            return Result<UserResponseDto>.Failure("Registration failed. Please try again.");
        }
    }
}
```

#### **Update Profile Command**
```csharp
// UserService.Application/Features/Users/UpdateProfile/UpdateUserProfileCommand.cs
public record UpdateUserProfileCommand : IRequest<Result<UserResponseDto>>
{
    public Guid UserId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? Bio { get; init; }
    public string? Website { get; init; }
}

// Handler
public class UpdateUserProfileHandler : IRequestHandler<UpdateUserProfileCommand, Result<UserResponseDto>>
{
    public async Task<Result<UserResponseDto>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user == null)
            return Result<UserResponseDto>.Failure("User not found");

        // Update personal info
        var newPersonalInfo = new PersonalInfo(request.FirstName, request.LastName);
        user.UpdatePersonalInfo(newPersonalInfo);

        // Update profile
        var newProfile = user.Profile.WithBio(request.Bio).WithWebsite(request.Website);
        user.UpdateProfile(newProfile);

        await _userRepository.UpdateAsync(user, cancellationToken);

        _logger.LogInformation("Profile updated for user {UserId}", request.UserId);

        return Result<UserResponseDto>.Success(UserMapper.ToResponseDto(user));
    }
}
```

#### **Update Avatar Command**
```csharp
// UserService.Application/Features/Users/UpdateAvatar/UpdateUserAvatarCommand.cs
public record UpdateUserAvatarCommand : IRequest<Result<string>>
{
    public Guid UserId { get; init; }
    public IFormFile ImageFile { get; init; } = null!;
}

// Handler
public class UpdateUserAvatarHandler : IRequestHandler<UpdateUserAvatarCommand, Result<string>>
{
    private readonly IUserRepository _userRepository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UpdateUserAvatarHandler> _logger;

    public async Task<Result<string>> Handle(UpdateUserAvatarCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        if (user == null)
            return Result<string>.Failure("User not found");

        try
        {
            // Upload to FileStorageService
            var fileStorageClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
            
            using var content = new MultipartFormDataContent();
            content.Add(new StreamContent(request.ImageFile.OpenReadStream()), "file", request.ImageFile.FileName);
            content.Add(new StringContent(request.UserId.ToString()), "userId");
            content.Add(new StringContent(FileConstants.UserFilePurposes.Avatar), "purpose");
            content.Add(new StringContent(FileConstants.EntityTypes.User), "entityType");
            content.Add(new StringContent(request.UserId.ToString()), "entityId");

            var response = await fileStorageClient.PostAsync("/api/files/upload", content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("FileStorageService upload failed: {StatusCode}", response.StatusCode);
                return Result<string>.Failure("File upload failed");
            }

            var fileResponse = await response.Content.ReadFromJsonAsync<FileResponseDto>(cancellationToken: cancellationToken);

            _logger.LogInformation("Avatar upload initiated for user {UserId}. FileId: {FileId}", 
                request.UserId, fileResponse.FileId);

            // Note: Avatar update will be completed via event handler when FileUploadedIntegrationEvent is received

            return Result<string>.Success(fileResponse.ObjectKey, "Avatar upload successful. Processing...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Avatar upload failed for user {UserId}", request.UserId);
            return Result<string>.Failure("Avatar upload failed");
        }
    }
}
```

### **Queries**

#### **Get User Query**
```csharp
// UserService.Application/Features/Users/GetUser/GetUserQuery.cs
public record GetUserQuery(Guid UserId) : IRequest<Result<UserResponseDto>>;

// Handler
public class GetUserHandler : IRequestHandler<GetUserQuery, Result<UserResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<GetUserHandler> _logger;

    public async Task<Result<UserResponseDto>> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken);
        
        if (user == null)
        {
            _logger.LogWarning("User not found: {UserId}", request.UserId);
            return Result<UserResponseDto>.Failure("User not found");
        }

        return Result<UserResponseDto>.Success(UserMapper.ToResponseDto(user));
    }
}
```

## 🔐 **Authentication Implementation**

### **OpenIddict Configuration**
```csharp
// Program.cs
builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
               .UseDbContext<UserDbContext>();
    })
    .AddServer(options =>
    {
        options.SetTokenEndpointUris("/api/auth/token")
               .SetUserinfoEndpointUris("/api/auth/userinfo")
               .SetIntrospectionEndpointUris("/api/auth/introspect");

        options.AllowPasswordFlow()
               .AllowRefreshTokenFlow()
               .AllowClientCredentialsFlow();

        options.AddEphemeralEncryptionKey()
               .AddEphemeralSigningKey();

        options.UseAspNetCore()
               .EnableTokenEndpointPassthrough()
               .EnableUserinfoEndpointPassthrough();
    });
```

### **Login Handler**
```csharp
// UserService.Application/Features/Auth/Login/LoginUserHandler.cs
public class LoginUserHandler : IRequestHandler<LoginUserCommand, Result<LoginResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUserSessionService _userSessionService;

    public async Task<Result<LoginResponseDto>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("User.Login");
        activity?.SetTag("user.email", request.Email);

        try
        {
            // Find user
            var user = await _userRepository.GetByEmailAsync(new Email(request.Email), cancellationToken);
            if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Failed login attempt for {Email}", request.Email);
                return Result<LoginResponseDto>.Failure("Invalid credentials");
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Login attempt for inactive user {Email}", request.Email);
                return Result<LoginResponseDto>.Failure("Account is deactivated");
            }

            // Generate tokens
            var tokens = await _tokenService.GenerateTokensAsync(user, cancellationToken);
            
            // Create session
            var session = await _userSessionService.CreateSessionAsync(
                user.Id, tokens.RefreshToken, request.DeviceInfo, request.IpAddress, cancellationToken);

            activity?.SetTag("login.success", true);
            activity?.SetTag("user.id", user.Id.ToString());

            _logger.LogInformation("Successful login for user {Email}. SessionId: {SessionId}", 
                request.Email, session.Id);

            return Result<LoginResponseDto>.Success(new LoginResponseDto
            {
                AccessToken = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken,
                ExpiresIn = tokens.ExpiresIn,
                User = UserMapper.ToResponseDto(user)
            });
        }
        catch (Exception ex)
        {
            activity?.SetTag("login.success", false);
            activity?.SetTag("error.message", ex.Message);
            _logger.LogError(ex, "Login failed for {Email}", request.Email);
            return Result<LoginResponseDto>.Failure("Login failed");
        }
    }
}
```

## 📡 **Event Handling**

### **Domain Event Handlers**
```csharp
// UserService.Application/EventHandlers/UserRegisteredEventHandler.cs
public class UserRegisteredEventHandler : INotificationHandler<UserRegisteredEvent>
{
    private readonly IEmailService _emailService;
    private readonly IEventPublisher _eventPublisher;

    public async Task Handle(UserRegisteredEvent notification, CancellationToken cancellationToken)
    {
        // Send welcome email
        await _emailService.SendWelcomeEmailAsync(
            notification.Email, 
            notification.FirstName, 
            cancellationToken);

        // Publish integration event
        await _eventPublisher.PublishAsync(new UserCreatedIntegrationEvent
        {
            UserId = notification.UserId.Value,
            Email = notification.Email,
            FirstName = notification.FirstName,
            LastName = notification.LastName,
            CreatedAt = notification.OccurredAt,
            Role = UserRole.User
        }, cancellationToken);
    }
}

// UserService.Application/EventHandlers/FileUploadedEventHandler.cs
public class FileUploadedIntegrationEventHandler : INotificationHandler<FileUploadedIntegrationEvent>
{
    private readonly IUserRepository _userRepository;

    public async Task Handle(FileUploadedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        // Only handle user-related files
        if (!FileConstants.ServiceBoundaries.ShouldProcessInUserService(notification.EntityType, notification.Purpose))
            return;

        // Update user avatar
        if (notification.EntityType.Equals(FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase) &&
            notification.Purpose.Equals(FileConstants.UserFilePurposes.Avatar, StringComparison.OrdinalIgnoreCase))
        {
            var user = await _userRepository.GetByIdAsync(new UserId(notification.EntityId), cancellationToken);
            if (user != null)
            {
                user.UpdateAvatar(new FileId(notification.FileId), notification.DownloadUrl);
                await _userRepository.UpdateAsync(user, cancellationToken);
            }
        }
    }
}
```

## 🧪 **Testing Patterns**

### **Unit Tests**
```csharp
// UserService.Tests/Application/Auth/RegisterUserHandlerTests.cs
public class RegisterUserHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly RegisterUserHandler _handler;

    public RegisterUserHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _emailServiceMock = new Mock<IEmailService>();
        
        _handler = new RegisterUserHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _emailServiceMock.Object,
            Mock.Of<ILogger<RegisterUserHandler>>());
    }

    [Fact]
    public async Task Handle_ValidRequest_ReturnsSuccessResult()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            Email = "test@example.com",
            Password = "SecurePassword123!",
            FirstName = "John",
            LastName = "Doe",
            AcceptTerms = true
        };

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _passwordHasherMock
            .Setup(x => x.HashPassword(command.Password))
            .Returns(new PasswordHash("hashed_password"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Email.Should().Be(command.Email);
        
        _userRepositoryMock.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
        _emailServiceMock.Verify(x => x.SendWelcomeEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ExistingEmail_ReturnsFailureResult()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            Email = "existing@example.com",
            Password = "SecurePassword123!",
            FirstName = "John",
            LastName = "Doe",
            AcceptTerms = true
        };

        var existingUser = CreateTestUser();
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("already exists");
        
        _userRepositoryMock.Verify(x => x.SaveAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
```

### **Integration Tests**
```csharp
// UserService.Tests/Integration/AuthenticationIntegrationTests.cs
[Collection("Integration")]
public class AuthenticationIntegrationTests : IClassFixture<UserServiceWebApplicationFactory>
{
    private readonly UserServiceWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthenticationIntegrationTests(UserServiceWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task RegisterUser_ValidRequest_ReturnsSuccess()
    {
        // Arrange
        var request = new RegisterUserRequest
        {
            Email = "integration.test@example.com",
            Password = "IntegrationTest123!",
            FirstName = "Integration",
            LastName = "Test",
            AcceptTerms = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<UserResponseDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Email.Should().Be(request.Email);
    }

    [Fact]
    public async Task LoginUser_ValidCredentials_ReturnsTokens()
    {
        // Arrange
        var user = await _factory.CreateTestUserAsync();
        var request = new LoginUserRequest
        {
            Email = user.Email,
            Password = "TestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().NotBeNullOrEmpty();
        result.Data.RefreshToken.Should().NotBeNullOrEmpty();
    }
}
```

## 🔗 **Related Documentation**

- [FileStorageService Integration](../FileStorageService/Integration-Guide.md) - File operations
- [Cross-Service Communication](../../integration/Cross-Service-Communication.md) - HTTP communication
- [Event-Driven Architecture](../../integration/Event-Driven-Architecture.md) - Event handling
- [Constants and Configuration](../../reference/Constants-and-Configuration.md) - Service constants
