using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog for logging from appsettings.json
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddOcelot();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Add health check endpoint
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Service = "ApiGateway", Timestamp = DateTime.UtcNow }));

await app.UseOcelot();

app.Run();
