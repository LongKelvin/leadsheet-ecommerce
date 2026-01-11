using LeadService.Application;
using LeadService.Application.Common;
using LeadService.Application.Mappers;
using LeadService.Infrastructure;
using LeadService.Infrastructure.Persistence;
using LeadService.Api.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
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

// Configure Storage Options for URL generation
builder.Services.Configure<StorageOptions>(
    builder.Configuration.GetSection(StorageOptions.SectionName));

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor(); // Required for JWT token propagation

// Add application layers following Clean Architecture
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add OpenAPI documentation with NSwag
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiConfigure();

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134";
        options.RequireHttpsMetadata = false; // Only for development
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Add health checks - connection string comes from Options via DI
builder.Services.AddHealthChecks();

var app = builder.Build();

// Initialize storage configuration for URL generation in mapper
var storageOptions = app.Configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>();
if (storageOptions != null)
{
    LeadSheetMapper.ConfigureStorage(storageOptions.PublicEndpoint, storageOptions.BucketName);
    app.Logger.LogInformation("Storage URL generation configured: {Endpoint}/{Bucket}", 
        storageOptions.PublicEndpoint, storageOptions.BucketName);
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi(settings =>
    {
        settings.DocumentPath = "/swagger/{documentName}/swagger.json";
        settings.EnableTryItOut = true;
    });
    
    // Redirect root to Swagger for easier testing
    app.MapGet("/", ctx =>
    {
        ctx.Response.Redirect("/swagger");
        return Task.CompletedTask;
    });
    
    app.UseCors("AllowFrontend");
}

app.UseRouting();

// Add authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

// Map controllers and health checks
app.MapControllers();
app.MapHealthChecks("/health");

// Database migration on startup (controlled by configuration)
if (app.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<LeadServiceDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        logger.LogInformation("Starting database migration...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Database migration completed successfully");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database migration failed");
    }
}

// Seed initial data if configured
if (app.Configuration.GetValue<bool>("AllowSeedDataAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<LeadService.Infrastructure.Data.DatabaseSeeder>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await seeder.SeedAsync();
        logger.LogInformation("Database seeding completed successfully");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database seeding failed");
    }
}

await app.RunAsync();
