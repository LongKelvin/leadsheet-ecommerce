using OrderService.Application;
using OrderService.Infrastructure;
using OrderService.Infrastructure.Configuration;
using OrderService.Api.Configs;

using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MANDATORY: Single-source configuration order
// Configuration providers are applied in order, with later sources overriding earlier ones
// WebApplication.CreateBuilder automatically loads:
// 1. appsettings.json
// 2. appsettings.{Environment}.json
// 3. User Secrets (Development only) - AUTOMATIC
// 4. Environment Variables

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

// Add JWT Authentication using Options pattern
var authOptions = builder.Configuration.GetSection(AuthenticationOptions.SectionName).Get<AuthenticationOptions>();
var authority = authOptions?.Authority ?? "https://localhost:5001";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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
var corsOrigins = builder.Configuration.GetSection("CorsOrigins").Get<string[]>() 
    ?? new[] { "http://localhost:4200", "https://localhost:4200", "http://localhost:5041", "https://localhost:5041" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins(corsOrigins)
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

// Database migration on startup (controlled by configuration)
if (app.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<OrderService.Infrastructure.Data.OrderDbContext>();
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