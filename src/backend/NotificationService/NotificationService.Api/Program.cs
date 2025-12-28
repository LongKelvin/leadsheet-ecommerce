using NotificationService.Infrastructure;
using Serilog;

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
