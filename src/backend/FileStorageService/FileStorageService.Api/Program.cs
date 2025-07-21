using FileStorageService.Api.Configs;
using FileStorageService.Application;
using FileStorageService.Infrastructure.Configuration;

using FluentValidation;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Validation.AspNetCore;

using Serilog;

using Shared.Infrastructure.Configurations;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables from the solution root directory
EnvLoader.LoadEnvFromSolutionRoot();
builder.Configuration.AddEnvironmentVariables();

// Logging - Configure Serilog early
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

Log.Information("Starting FileStorageService API");

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Use the same OpenAPI configuration as UserService
builder.Services.AddOpenApiConfigure();

// Configure OpenIddict validation for microservices
builder.Services.AddOpenIddict()
    .AddValidation(options =>
    {
        // Determine UserService URL based on environment
        var userServiceUrl = DetermineUserServiceUrl();
        
        Log.Information("UserService URL: {UserServiceUrl}", userServiceUrl);
        
        options.SetIssuer(userServiceUrl);
        options.AddAudiences("resource_server");
        
        // Configure for ASP.NET Core
        options.UseAspNetCore();
    });

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireFileAccess", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("scope", "userservice_api");
    });
});

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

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

static string DetermineUserServiceUrl()
{
    // Check if running in Docker container
    var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                              Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";
    
    if (isDockerEnvironment)
    {
        // Running in Docker - use Docker service name
        return "http://userservice:80";
    }
    
    // Local or hybrid development - always use localhost
    // In hybrid mode: Infrastructure in Docker, UserService locally on localhost:5000
    return "http://localhost:5000";
}
