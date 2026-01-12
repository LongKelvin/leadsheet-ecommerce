using Microsoft.EntityFrameworkCore;
using MassTransit;
using Microsoft.Extensions.Options;
using PaymentService.Api.Middleware;
using PaymentService.Api.Configs;
using PaymentService.Application.Commands.CreatePayment;
using PaymentService.Infrastructure;
using PaymentService.Infrastructure.Configuration;
using PaymentService.Infrastructure.Data;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure configuration sources explicitly
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// Add User Secrets only in Development (non-container) environment
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true, reloadOnChange: true);
}

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.WithProperty("Service", "PaymentService")
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting PaymentService API");

    // Add controllers with JSON options
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        });

    // Add MediatR
    builder.Services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssembly(typeof(CreatePaymentCommand).Assembly);
    });

    // Add Infrastructure services (Database, Providers, Messaging)
    builder.Services.AddInfrastructure(builder.Configuration);

    // Add CORS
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

    // Add OpenAPI/Swagger via NSwag
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddOpenApiConfigure();

    // Add Authentication (JWT Bearer) using AuthenticationOptions
    builder.Services.AddAuthentication("Bearer")
        .AddJwtBearer("Bearer", options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.Audience = "payment-api";
        });

    // Post-configure JWT options using AuthenticationOptions
    builder.Services.AddOptions<Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>("Bearer")
        .PostConfigure<IOptions<AuthenticationOptions>>((options, authOptions) =>
        {
            options.Authority = authOptions.Value.Authority;
        });

    builder.Services.AddAuthorization();

    // Add Health Checks using DatabaseOptions
    builder.Services.AddHealthChecks()
        .AddNpgSql(sp =>
        {
            var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return dbOptions.PaymentDbContext;
        }, name: "database");

    var app = builder.Build();

    // Database migration on startup (controlled by configuration)
    if (app.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        try
        {
            Log.Information("Starting database migration...");
            await dbContext.Database.MigrateAsync();
            Log.Information("Database migration completed successfully");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Database migration failed");
        }
    }

    // Configure middleware pipeline
    app.UseSerilogRequestLogging();

    app.UseCors("AllowAll");

    // Idempotency middleware - applies to all requests
    app.UseMiddleware<IdempotencyMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseOpenApi();
        app.UseSwaggerUi();
        
        // Redirect root to Swagger for easier testing
        app.MapGet("/", ctx =>
        {
            ctx.Response.Redirect("/swagger");
            return Task.CompletedTask;
        });
    }

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    Log.Information("PaymentService API configured successfully, starting...");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "PaymentService API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
