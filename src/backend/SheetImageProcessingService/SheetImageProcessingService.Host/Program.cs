using Serilog;
using Serilog.Events;

using SheetImageProcessingService.Application;
using SheetImageProcessingService.Infrastructure;

// Configure Serilog early (bootstrap logger)
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "SheetImageProcessingService")
    .Enrich.WithMachineName()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting SheetImageProcessingService...");

    var builder = Host.CreateApplicationBuilder(args);

    // MANDATORY: Single-source configuration order
    // Configuration providers are applied in order, with later sources overriding earlier ones
    // 1. appsettings.json (already loaded by CreateApplicationBuilder)
    // 2. appsettings.{Environment}.json (already loaded by CreateApplicationBuilder)
    // 3. User Secrets (Development only) - loaded here
    // 4. Environment Variables - loaded here
    // Later sources override earlier ones - this is .NET's native configuration system
    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration.AddUserSecrets<Program>(optional: true);
    }
    builder.Configuration.AddEnvironmentVariables();

    // Replace bootstrap logger with configured logger
    builder.Services.AddSerilog((services, loggerConfiguration) =>
    {
        var configuration = services.GetRequiredService<IConfiguration>();

        loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Service", "SheetImageProcessingService")
            .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
            .Enrich.WithMachineName();
    });

    // Register application and infrastructure services
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Add health checks
    builder.Services.AddHealthChecks();

    var host = builder.Build();

    Log.Information("SheetImageProcessingService configured successfully");
    Log.Information("Environment: {Environment}", builder.Environment.EnvironmentName);

    await host.RunAsync();

    Log.Information("SheetImageProcessingService stopped gracefully");
    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "SheetImageProcessingService terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}