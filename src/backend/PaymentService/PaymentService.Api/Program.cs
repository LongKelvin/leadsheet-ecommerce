using Microsoft.EntityFrameworkCore;

using PaymentService.Api.Middleware;
using PaymentService.Application.Commands.CreatePayment;
using PaymentService.Infrastructure;
using PaymentService.Infrastructure.Data;

using Serilog;

using Shared.Infrastructure.Configurations;

// Load environment variables from .env.local (or .env.docker/.env)
EnvLoader.LoadEnvFromSolutionRoot();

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
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    // Add OpenAPI/Swagger
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "PaymentService API",
            Version = "v1",
            Description = "Payment processing service with Stripe integration"
        });
    });

    // Add Authentication (JWT Bearer)
    builder.Services.AddAuthentication("Bearer")
        .AddJwtBearer("Bearer", options =>
        {
            options.Authority = builder.Configuration["Authentication:Authority"];
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.Audience = "payment-api";
        });

    builder.Services.AddAuthorization();

    // Add Health Checks
    var connectionString = $"Host={builder.Configuration["Database:Host"]};Port={builder.Configuration["Database:Port"]};Database={builder.Configuration["Database:Database"]};Username={builder.Configuration["Database:Username"]};Password={builder.Configuration["Database:Password"]};";
    builder.Services.AddHealthChecks()
        .AddNpgSql(connectionString, name: "database");

    var app = builder.Build();

    // Run database migrations in development
    if (app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        try
        {
            Log.Information("Running database migrations...");
            await dbContext.Database.MigrateAsync();
            Log.Information("Database migrations completed successfully");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error running database migrations");
        }
    }

    // Configure middleware pipeline
    app.UseSerilogRequestLogging();

    app.UseCors("AllowAll");

    // Idempotency middleware - applies to all requests
    app.UseMiddleware<IdempotencyMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "PaymentService API v1");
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
