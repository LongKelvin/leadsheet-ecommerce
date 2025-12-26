using FileStorageService.Api.Authentication;
using FileStorageService.Api.Configs;
using FileStorageService.Api.Services;
using FileStorageService.Application;
using FileStorageService.Infrastructure.Configuration;

using FluentValidation;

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

// Configuration is automatically loaded in this order:
// 1. appsettings.json
// 2. appsettings.{Environment}.json
// 3. User Secrets (Development only)
// 4. Environment Variables

// Configure URLs based on environment variables
var fileStoragePort = Environment.GetEnvironmentVariable("FILE_STORAGE_PORT") ?? "5240";
builder.WebHost.UseUrls($"http://localhost:{fileStoragePort}");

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
        options.Authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134";
        options.RequireHttpsMetadata = false; // Only for development
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134",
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
