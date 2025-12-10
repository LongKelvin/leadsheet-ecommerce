using Serilog;
using Serilog.Events;

using Shared.Infrastructure.Configurations;

using SheetImageProcessingService.Application;
using SheetImageProcessingService.Infrastructure;

// Configure Serilog early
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

    // Load .env file if exists (development)
    // Load environment variables from the solution root directory
    EnvLoader.LoadEnvFromSolutionRoot();
    builder.Configuration.AddEnvironmentVariables();

    //if (File.Exists(envFile))
    //{
    //    Log.Information("Loading environment variables from .env file");
    //    foreach (var line in File.ReadAllLines(envFile))
    //    {
    //        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
    //            continue;

    //        var parts = line.Split('=', 2);
    //        if (parts.Length == 2)
    //        {
    //            Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
    //        }
    //    }
    //}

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