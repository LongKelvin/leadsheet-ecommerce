using NotificationService.Infrastructure;
using Serilog;
using Shared.Infrastructure.Configurations;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables from .env file BEFORE building configuration
EnvLoader.LoadEnvFromSolutionRoot();
builder.Configuration.AddEnvironmentVariables();

// Configure URLs based on environment variables
var notificationPort = Environment.GetEnvironmentVariable("NOTIFICATION_SERVICE_PORT") ?? "5143";
builder.WebHost.UseUrls($"http://localhost:{notificationPort}");

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

Log.Information("Starting NotificationService API");

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "NotificationService API";
    config.Description = "Email notification service for transactional emails";
    config.Version = "v1";
});

// Register infrastructure services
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

try
{
    Log.Information("NotificationService API started successfully on port {Port}", notificationPort);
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
