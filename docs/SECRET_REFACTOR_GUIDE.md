# Secret Configuration Refactor Guide

**Status**: Based on successful UserService implementation  
**Date**: December 26, 2025  
**Applies To**: LeadService, OrderService, FileStorageService, PaymentService, and future services

---

## 🎯 Objectives

1. **Remove all hardcoded secrets** from appsettings.json and appsettings.Development.json
2. **Use .NET's native configuration hierarchy** (no custom env loaders)
3. **Implement Options pattern** with fail-fast validation
4. **Single-source secret loading** from user-secrets OR environment variables
5. **Configure Serilog** for proper file logging

---

## 📋 Refactor Checklist

### Phase 1: Clean Configuration Files

- [ ] Open `appsettings.json` - replace ALL secret values with empty strings `""`
- [ ] Open `appsettings.Development.json` - replace ALL secret values with empty strings `""`
- [ ] Keep the JSON structure intact (keys must exist, values must be empty)
- [ ] Never commit real secrets to git

**Secrets to clean:**
- Database connection strings
- API keys (Stripe, Google, etc.)
- SMTP passwords
- Service tokens
- OAuth client secrets
- Signing keys
- RabbitMQ credentials
- Redis passwords
- MinIO/S3 credentials

### Phase 2: Create Options Classes

Create strongly-typed Options classes for each configuration section containing secrets.

**Required attributes:**
```csharp
using System.ComponentModel.DataAnnotations;

public class YourOptions
{
    public const string SectionName = "YourSection";
    
    [Required(ErrorMessage = "YourSection:SecretKey is required")]
    public string SecretKey { get; init; } = default!;
    
    [EmailAddress]
    public string Email { get; init; } = default!;
    
    [Range(1, 65535)]
    public int Port { get; init; }
    
    [Url]
    public string ApiUrl { get; init; } = default!;
}
```

**Location:** `{Service}.Infrastructure/Configuration/` or `{Service}.Application/Common/Models/`

**Common Options classes needed:**
1. `DatabaseOptions` - ConnectionStrings
2. `RabbitMQOptions` - Message broker config (use correct property names: `HostName`, `UserName`, `Password`)
3. `RedisOptions` - Cache connection (if used)
4. Service-specific: Stripe, MinIO, Email, etc.

### Phase 3: Update Program.cs

**Remove custom configuration loading:**
```csharp
// ❌ DELETE THIS
EnvLoader.LoadEnvFromSolutionRoot();
// ❌ DELETE THIS
PostgresConnectionStringBuilder.Build(config);
```

**Use standard configuration hierarchy:**
```csharp
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog FIRST
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Configuration is automatically loaded in this order:
// 1. appsettings.json
// 2. appsettings.{Environment}.json
// 3. User Secrets (Development only)
// 4. Environment Variables
// Later sources override earlier ones

// No manual configuration needed - it's automatic!
```

**Add Serilog configuration to appsettings.Development.json:**
```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "C:\\ProjectLogs\\YourService\\yourservice-.log",
          "rollingInterval": "Day",
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      }
    ]
  }
}
```

### Phase 4: Update DependencyInjection.cs

**Replace manual configuration binding with Options pattern:**

```csharp
// ❌ DELETE double-indirection methods like this:
private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
{
    var hostKey = config["RabbitMq:Host"];
    var host = config[hostKey];
    // ...
}

// ✅ REPLACE WITH Options pattern:
public static IServiceCollection AddInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // Register Options with validation
    services.AddOptions<DatabaseOptions>()
        .Bind(configuration.GetSection(DatabaseOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    
    services.AddOptions<RabbitMQOptions>()
        .Bind(configuration.GetSection(RabbitMQOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    
    services.AddOptions<RedisOptions>()
        .Bind(configuration.GetSection(RedisOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    
    // Use Options in service registration
    services.AddDbContext<YourDbContext>((serviceProvider, options) =>
    {
        var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        options.UseNpgsql(dbOptions.YourDbContext);
    });
    
    services.AddStackExchangeRedisCache(options =>
    {
        var redisOptions = configuration
            .GetSection(RedisOptions.SectionName)
            .Get<RedisOptions>();
        options.Configuration = redisOptions?.ConnectionString;
    });
    
    return services;
}
```

### Phase 5: Update Service Classes

**Change from IConfiguration to IOptions:**

```csharp
// ❌ OLD WAY
public class EmailService
{
    private readonly IConfiguration _configuration;
    
    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
        var host = _configuration["EmailSettings:SmtpHost"]; // Not validated!
    }
}

// ✅ NEW WAY
public class EmailService
{
    private readonly EmailSettings _emailSettings;
    
    public EmailService(IOptions<EmailSettings> emailSettings)
    {
        _emailSettings = emailSettings.Value; // Already validated at startup!
    }
}
```

**Update all consumers of configuration:**
- Background services (HostedService classes)
- Repositories
- HTTP clients
- Message consumers

### Phase 6: Update Centralized Setup Script

The setup script `devops/scripts/setup-user-secrets.ps1` needs to be updated with your service's secrets.

**Add your service to the `$serviceConfig` hashtable:**

```powershell
YourService = @{
    ProjectPath = "src/backend/YourService/YourService.Api"
    Secrets = @(
        @{ Key = "ConnectionStrings:YourDbContext"; EnvVar = "ConnectionStrings__YourDbContext" }
        @{ Key = "RabbitMq:HostName"; EnvVar = "RabbitMq__Host" }
        @{ Key = "RabbitMq:Port"; EnvVar = "RabbitMq__Port" }
        @{ Key = "RabbitMq:UserName"; EnvVar = "RabbitMq__User" }
        @{ Key = "RabbitMq:Password"; EnvVar = "RabbitMq__Pass" }
        # Add service-specific secrets
    )
}
```

**Property name mapping (CRITICAL):**
- Configuration uses colon syntax: `RabbitMq:HostName`
- Environment variables use double-underscore: `RabbitMq__Host`
- Property names in C# must match: `public string HostName { get; set; }`

### Phase 7: Update .env.local

Add your service's secrets to `devops/.env.local`:

```bash
# Build connection string components
ConnectionStrings__YourDbContext=Host=${POSTGRES_HOST};Port=${POSTGRES_PORT};Database=${YOUR_DB_NAME};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}

# Service-specific secrets
YourService__ApiKey=your-api-key-here
```

The centralized script will automatically load these.

### Phase 8: Create Log Directory

```powershell
# Create log directory (do this once per service)
New-Item -ItemType Directory -Path "C:\ProjectLogs\YourService" -Force
```

---

## 🚀 Running the Refactor

### Step-by-Step Process

1. **Backup current configuration**
   ```powershell
   git checkout -b refactor/yourservice-config-secrets
   ```

2. **Clean appsettings files** (Phase 1)
   - Replace all secret values with `""`
   - Commit: `git commit -m "Clean secrets from appsettings files"`

3. **Create Options classes** (Phase 2)
   - Add validation attributes
   - Commit: `git commit -m "Add Options classes with validation"`

4. **Update Program.cs** (Phase 3)
   - Remove custom env loaders
   - Add Serilog
   - Commit: `git commit -m "Configure standard config hierarchy and Serilog"`

5. **Update DependencyInjection.cs** (Phase 4)
   - Replace double-indirection with Options pattern
   - Commit: `git commit -m "Refactor to Options pattern with fail-fast validation"`

6. **Update service classes** (Phase 5)
   - Change IConfiguration to IOptions
   - Commit: `git commit -m "Update services to use Options pattern"`

7. **Update setup script** (Phase 6)
   - Add your service to `setup-user-secrets.ps1`
   - Commit: `git commit -m "Add YourService to centralized setup script"`

8. **Test locally**
   ```powershell
   # Setup user secrets
   .\devops\scripts\setup-user-secrets.ps1 -Services @("YourService")
   
   # Create log directory
   New-Item -ItemType Directory -Path "C:\ProjectLogs\YourService" -Force
   
   # Run service
   cd src\backend\YourService\YourService.Api
   dotnet run
   ```

9. **Verify everything works:**
   - ✅ No startup errors about missing configuration
   - ✅ Database connects successfully
   - ✅ RabbitMQ consumers connect
   - ✅ Redis connects (if used)
   - ✅ Log files created in `C:\ProjectLogs\YourService\`
   - ✅ All functionality works as before

---

## 🔍 Common Issues & Solutions

### Issue: "Configuration value 'SomeSecret' not found"

**Cause:** Secret not set in user-secrets  
**Solution:** 
```powershell
cd src/backend/YourService/YourService.Api
dotnet user-secrets set "SomeSection:SomeSecret" "value"
```

Or rerun setup script:
```powershell
.\devops\scripts\setup-user-secrets.ps1 -Services @("YourService")
```

### Issue: RabbitMQ authentication failure

**Cause 1:** Wrong property names in Options class  
**Solution:** Properties must be `HostName`, `UserName`, `Password` (not `Host`, `User`, `Pass`)

**Cause 2:** RabbitMQ container using default credentials  
**Solution:**
```powershell
# Restart infrastructure
.\devops\scripts\restart-infrastructure.ps1
```

Or manually:
```bash
cd devops
docker-compose -f docker-compose.infrastructure.yaml down
docker-compose -f docker-compose.infrastructure.yaml up -d
```

### Issue: Serilog not creating log files

**Cause 1:** Directory doesn't exist  
**Solution:**
```powershell
New-Item -ItemType Directory -Path "C:\ProjectLogs\YourService" -Force
```

**Cause 2:** Serilog not configured in Program.cs  
**Solution:** Add `builder.Host.UseSerilog(...)` before building the app

### Issue: Options validation fails on startup

**Cause:** Missing required secret  
**Solution:** This is **by design** (fail-fast). Check error message for which secret is missing:
```
System.Options.OptionsValidationException: DataAnnotation validation failed for 'RabbitMQOptions' members: 'Password' with the error: 'RabbitMq:Password is required'.
```

Then set it:
```powershell
dotnet user-secrets set "RabbitMq:Password" "admin@123"
```

### Issue: Redis connection error with password

**Cause:** Development Redis container has no password  
**Solution:** Connection string should be just `localhost:6379` (no password parameter)

---

## 📊 Property Name Reference

### RabbitMQ Options (CRITICAL - Common Mistake)

| Configuration Key | Options Property | Environment Variable |
|-------------------|------------------|----------------------|
| `RabbitMq:HostName` | `HostName` | `RabbitMq__Host` |
| `RabbitMq:Port` | `Port` | `RabbitMq__Port` |
| `RabbitMq:UserName` | `UserName` | `RabbitMq__User` |
| `RabbitMq:Password` | `Password` | `RabbitMq__Pass` |
| `RabbitMq:VirtualHost` | `VirtualHost` | `RabbitMq__VirtualHost` |
| `RabbitMq:ExchangeName` | `ExchangeName` | `RabbitMq__Exchange` |

### Redis Options

| Configuration Key | Options Property | Environment Variable |
|-------------------|------------------|----------------------|
| `Redis:ConnectionString` | `ConnectionString` | `Redis__ConnectionString` |

**Note:** Development Redis has NO password: `localhost:6379`

### Database Options

| Configuration Key | Options Property | Environment Variable |
|-------------------|------------------|----------------------|
| `ConnectionStrings:YourDbContext` | `YourDbContext` | `ConnectionStrings__YourDbContext` |

---

## 🎓 Key Principles (From UserService Success)

### 1. **No Custom Configuration Loading**
- ❌ No `EnvLoader.LoadEnv()`
- ❌ No manual `Environment.GetEnvironmentVariable()`
- ✅ Use .NET's built-in configuration system

### 2. **No Double-Indirection**
```csharp
// ❌ BAD (double-indirection)
var keyName = config["SomeSection:KeyName"]; // = "SOME_ENV_VAR"
var value = Environment.GetEnvironmentVariable(keyName);

// ✅ GOOD (single source)
var value = config["SomeSection:KeyName"]; // Already has value from env var!
```

### 3. **Fail-Fast Validation**
```csharp
// App crashes at startup if secrets missing - this is GOOD!
services.AddOptions<YourOptions>()
    .Bind(configuration.GetSection("YourSection"))
    .ValidateDataAnnotations()
    .ValidateOnStart(); // ← Validates immediately on app start
```

### 4. **Options Pattern Everywhere**
```csharp
// ✅ Inject IOptions<T>, not IConfiguration
public class YourService
{
    private readonly YourOptions _options;
    
    public YourService(IOptions<YourOptions> options)
    {
        _options = options.Value; // Already validated!
    }
}
```

### 5. **Single Source of Truth**
Secrets come from **ONE** source (never multiple):
- **Development:** User Secrets (stored in `%APPDATA%\Microsoft\UserSecrets`)
- **Production:** Environment Variables (set by hosting platform)

The application code is **unaware** of which source is used.

---

## ✅ Success Criteria

Your refactor is complete when:

1. ✅ **No secrets in git**: All appsettings files have empty strings for secrets
2. ✅ **Build succeeds**: No compilation errors
3. ✅ **Startup succeeds**: Service starts without configuration errors
4. ✅ **Database connects**: Can query database successfully
5. ✅ **RabbitMQ connects**: Consumers start without authentication errors
6. ✅ **Redis connects**: Cache operations work (if applicable)
7. ✅ **Logs created**: Files appear in `C:\ProjectLogs\YourService\`
8. ✅ **Validation works**: Service fails fast with clear error if secret missing
9. ✅ **Visual Studio works**: Can run with F5 using user-secrets
10. ✅ **CLI works**: Can run with `dotnet run` after setup script

---

## 📚 Reference Implementation

See **UserService** for complete working example:
- `src/backend/UserService/UserService.Api/Program.cs` - Configuration setup
- `src/backend/UserService/UserService.Infrastructure/DependencyInjection.cs` - Options registration
- `src/backend/UserService/UserService.Infrastructure/Configuration/` - Options classes
- `devops/scripts/setup-user-secrets.ps1` - Centralized setup script

---

## 🤝 Support

If you encounter issues:

1. Check the **Common Issues** section above
2. Review the **UserService** implementation
3. Run the centralized setup script: `.\devops\scripts\setup-user-secrets.ps1`
4. Verify infrastructure is running: `docker ps`
5. Check log files in `C:\ProjectLogs\YourService\`

---

**Last Updated**: December 26, 2025  
**Based On**: UserService successful refactor  
**Status**: Production-ready pattern
