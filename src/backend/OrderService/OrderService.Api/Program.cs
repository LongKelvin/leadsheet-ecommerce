using OrderService.Application;
using OrderService.Infrastructure;
using OrderService.Api.Configs;

using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

using Shared.Infrastructure.Configurations;

// Load environment variables FIRST (before WebApplicationBuilder creation)
EnvLoader.LoadEnvFromSolutionRoot();

var builder = WebApplication.CreateBuilder(args);

// Configuration loading order:
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

builder.Configuration.AddEnvironmentVariables();

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddHttpContextAccessor(); // Required for JWT token propagation
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add OpenAPI documentation with NSwag
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiConfigure();

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "https://localhost:5001";
        options.Authority = authority;
        options.RequireHttpsMetadata = false; // Only for development
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = authority,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Add CORS - Allow frontend and API Gateway
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",   // Frontend dev server
                "https://localhost:4200",  // Frontend HTTPS
                "http://localhost:5041",   // API Gateway
                "https://localhost:5041"   // API Gateway HTTPS
            )
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

WebApplication app;
try
{
    Log.Information("Building application...");
    app = builder.Build();
    Log.Information("Application built successfully");
}
catch (Exception ex)
{
    Log.Fatal(ex, "Failed to build application");
    throw;
}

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
}

// IMPORTANT: CORS must come BEFORE routing and authentication
app.UseCors("AllowAll");

app.UseRouting();

app.UseSerilogRequestLogging();

// Don't use HTTPS redirection when behind API Gateway
// The gateway handles HTTPS termination
// app.UseHttpsRedirection();

// Add authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");

try
{
    Log.Information("Starting OrderService API...");
    app.Run();
    Log.Information("OrderService API stopped gracefully");
}
catch (Exception ex)
{
    Log.Fatal(ex, "OrderService API failed to start");
    throw;
}
finally
{
    Log.CloseAndFlush();
}