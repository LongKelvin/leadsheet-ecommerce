using NotificationService.Infrastructure;
using Serilog;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuration is automatically loaded:
// 1. appsettings.json
// 2. appsettings.{Environment}.json
// 3. User Secrets (Development only) - AUTOMATIC for WebApplication
// 4. Environment Variables

// Add User Secrets in Development
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true, reloadOnChange: true);
}

// Configure Serilog with Microsoft.Hosting.Lifetime override
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

Log.Information("Starting NotificationService API");

try
{
    // Add services
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddOpenApiDocument(config =>
    {
        config.Title = "NotificationService API";
        config.Description = "Email notification service for transactional emails";
        config.Version = "v1";
    });

    // Register infrastructure services (includes Options registration)
    builder.Services.AddInfrastructure(builder.Configuration);

    var app = builder.Build();

    // Database migration on startup (controlled by configuration)
    if (app.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NotificationService.Infrastructure.Persistence.NotificationDbContext>();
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

    // Configure HTTP pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseOpenApi();
        app.UseSwaggerUi();
        app.MapGet("/", ctx =>
        {
            ctx.Response.Redirect("/swagger");
            return Task.CompletedTask;
        });
    }

    app.UseSerilogRequestLogging();
    app.MapControllers();

    // Health check
    app.MapGet("/api/health", () =>
    {
        Log.Information("Health check endpoint called");
        return Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow });
    });

    Log.Information("NotificationService API configured successfully, starting...");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "NotificationService API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
