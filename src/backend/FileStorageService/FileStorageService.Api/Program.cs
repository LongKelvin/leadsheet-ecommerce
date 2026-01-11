using FileStorageService.Api.Authentication;
using FileStorageService.Api.Configs;
using FileStorageService.Api.Services;
using FileStorageService.Application;
using FileStorageService.Infrastructure.Configuration;

using FluentValidation;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Serilog;

using Shared.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog FIRST
//builder.Host.UseSerilog((context, services, configuration) => configuration
//    .ReadFrom.Configuration(context.Configuration)
//    .ReadFrom.Services(services)
//    .Enrich.FromLogContext());


Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// MANDATORY: Single-source configuration order
// Configuration providers are applied in order, with later sources overriding earlier ones
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddUserSecrets<Program>(optional: builder.Environment.IsDevelopment())
    .AddEnvironmentVariables();

// Bind ServiceUrlsOptions early for port configuration
var serviceUrlsOptions = builder.Configuration
    .GetSection(ServiceUrlsOptions.SectionName)
    .Get<ServiceUrlsOptions>() ?? new ServiceUrlsOptions();

// Configure URLs based on configuration - skip in container environment (let ASPNETCORE_URLS or default port 80/8080 be used)
var isRunningInContainer = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
if (!isRunningInContainer)
{
    builder.WebHost.UseUrls($"http://localhost:{serviceUrlsOptions.FileStoragePort}");
}

Log.Information("Starting FileStorageService API");

// Add services
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Configure camelCase JSON serialization for cross-language compatibility
        // This transforms C# PascalCase properties (ObjectKey, FileId) to camelCase (objectKey, fileId)
        // Required for Python consumers expecting snake_case/camelCase JSON keys
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();

// Use the same OpenAPI configuration as UserService
builder.Services.AddOpenApiConfigure();

// Configure Gateway-Based Authentication with JWT fallback
// FileStorageService trusts the API Gateway to validate tokens, but also supports direct JWT for development
builder.Services.AddAuthentication("Gateway")
    .AddScheme<GatewayAuthenticationSchemeOptions, GatewayAuthenticationHandler>(
        "Gateway", options => { })
    .AddJwtBearer("JWT", options =>
    {
        options.Authority = serviceUrlsOptions.OidcAuthority;
        options.RequireHttpsMetadata = false; // Only for development
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = serviceUrlsOptions.OidcAuthority,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireFileAccess", policy =>
    {
        policy.RequireAuthenticatedUser();
        // Trust that gateway has already validated the user
    });
});

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Register HTTP context accessor and user context service
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserContextService, UserContextService>();

// Add service communication infrastructure for microservices
builder.Services.AddServiceCommunication();

// Register service clients for inter-service communication
builder.Services.AddScoped<UserServiceClient>();

// Register Application and Infrastructure dependencies
builder.Services.AddApplication(builder.Configuration); // Extension method from Application layer
builder.Services.AddInfrastructure(builder.Configuration); // Extension from Infrastructure layer

var app = builder.Build();

// Apply database migrations on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FileStorageService.Infrastructure.Persistence.FileStorageDbContext>();
    try
    {
        Log.Information("Applying database migrations for FileStorageService...");
        await dbContext.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Failed to apply database migrations");
        throw;
    }
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
    // Redirect root to Swagger for easier testing
    app.MapGet("/", ctx =>
    {
        ctx.Response.Redirect("/swagger");
        return Task.CompletedTask;
    });
}

app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () =>
{
    Log.Information("Health check endpoint called");
    return Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow });
});

try
{
    Log.Information("FileStorageService API started successfully");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
