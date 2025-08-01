using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Shared.Infrastructure.Configurations;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables from the solution root directory
EnvLoader.LoadEnvFromSolutionRoot();
builder.Configuration.AddEnvironmentVariables();

// Add Ocelot configuration based on environment
var environment = builder.Environment.EnvironmentName;
var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                          Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";

string ocelotConfigFile;
if (isDockerEnvironment)
{
    ocelotConfigFile = "Ocelot.Docker.json";
}
else if (environment == "Development")
{
    ocelotConfigFile = "Ocelot.Development.json";
}
else
{
    ocelotConfigFile = "Ocelot.json";
}

Log.Information("Using Ocelot configuration file: {ConfigFile}", ocelotConfigFile);
builder.Configuration.AddJsonFile(ocelotConfigFile, optional: false, reloadOnChange: true);

// Configure Serilog for logging from appsettings.json
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// Configure JWT Authentication for the Gateway
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        // Determine UserService URL based on environment
        var userServiceUrl = DetermineUserServiceUrl();
        
        Log.Information("UserService URL for token validation: {UserServiceUrl}", userServiceUrl);
        
        options.Authority = userServiceUrl;
        options.Audience = "resource_server";
        options.RequireHttpsMetadata = false; // For development
        
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5)
        };
        
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Log.Warning("JWT Authentication failed: {Error}", context.Exception.Message);
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Log.Information("JWT Token validated successfully for user: {User}", 
                    context.Principal?.Identity?.Name ?? "Unknown");
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// Add CORS for frontend access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "https://app.leadsheet.com")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .SetIsOriginAllowed(origin => true); // Allow any origin in development
    });
});

builder.Services.AddOcelot();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Enable CORS
app.UseCors("AllowFrontend");

// Add authentication middleware before Ocelot
app.UseAuthentication();
app.UseAuthorization();

// Add health check endpoint
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Service = "ApiGateway", Timestamp = DateTime.UtcNow }));

await app.UseOcelot();

app.Run();

static string DetermineUserServiceUrl()
{
    // Check if running in Docker container
    var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                              Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";
    
    if (isDockerEnvironment)
    {
        // Running in Docker - use Docker service name
        return "http://userservice:80";
    }
    
    // Local or hybrid development - use localhost with correct port
    return "https://localhost:5134"; // UserService development port
}
