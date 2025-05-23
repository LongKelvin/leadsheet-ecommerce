using Microsoft.Extensions.Configuration;

using Serilog;
using Serilog.Core;

namespace Shared.Common.Logging
{
    public static class SerilogConfiguration
    {
        public static Logger ConfigureLogger(IConfiguration configuration)
        {
            var logFilePath = configuration["Serilog:WriteTo:File:Path"] ?? "logs/leadsheet-services-.log";

            return new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
                .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
                )
                .WriteTo.File(
                    path: logFilePath,
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
                )
                .ReadFrom.Configuration(configuration)
                .CreateLogger();
        }
    }
}
