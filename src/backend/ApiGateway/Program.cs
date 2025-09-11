using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using Serilog;
using Shared.Infrastructure.Configurations;
using System.Text.Json;
using OpenIddict.Abstractions;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables from the solution root directory
EnvLoader.LoadEnvFromSolutionRoot();
builder.Configuration.AddEnvironmentVariables();



// Add Ocelot configuration based on environment with environment variable resolution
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

// Load and resolve environment variables in Ocelot configuration
var ocelotConfigPath = Path.Combine(builder.Environment.ContentRootPath, ocelotConfigFile);
var ocelotConfigContent = await File.ReadAllTextAsync(ocelotConfigPath);

// Resolve environment variables in the configuration
ocelotConfigContent = ResolveEnvironmentVariables(ocelotConfigContent, builder.Configuration);

// Create a temporary file with resolved configuration
var tempConfigPath = Path.Combine(Path.GetTempPath(), $"ocelot-resolved-{Guid.NewGuid()}.json");
await File.WriteAllTextAsync(tempConfigPath, ocelotConfigContent);

builder.Configuration.AddJsonFile(tempConfigPath, optional: false, reloadOnChange: false);

// Configure Serilog for logging from appsettings.json
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// Configure JWT Authentication for the Gateway - Simple pass-through configuration
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        // Configure for development - pass-through tokens to downstream services
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = false, // Let downstream services validate
            ValidateIssuer = false,           // Let downstream services validate
            ValidateAudience = false,         // Let downstream services validate
            ValidateLifetime = false,         // Let downstream services validate
            RequireExpirationTime = false,
            RequireSignedTokens = false,      // Allow pass-through
            ClockSkew = TimeSpan.FromMinutes(5)
        };
        
        // Configure detailed token handling
        options.IncludeErrorDetails = true;
        options.SaveToken = true;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // Try multiple ways to get the token
                var token = context.Token;
                Log.Information("Initial context token: {Token}", token ?? "NULL");
                
                // Method 1: Check if token is already in context
                if (string.IsNullOrEmpty(token))
                {
                    // Method 2: Get from Authorization header
                    var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                    Log.Information("Authorization header: {AuthHeader}", authHeader ?? "NULL");
                    
                    if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        token = authHeader.Substring("Bearer ".Length).Trim();
                        Log.Information("Token extracted from Bearer header: {Token}", token.Substring(0, Math.Min(50, token.Length)) + "...");
                    }
                }
                
                // Method 3: Check query parameter (fallback)
                if (string.IsNullOrEmpty(token))
                {
                    token = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(token))
                    {
                        Log.Information("Token extracted from query parameter");
                    }
                }
                
                // Set the token in the context
                if (!string.IsNullOrEmpty(token))
                {
                    context.Token = token;
                    Log.Information("Token successfully set in context: {Token}", token.Substring(0, Math.Min(50, token.Length)) + "...");
                }
                else
                {
                    Log.Warning("No token could be extracted from any source");
                }
                
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                Log.Information("JWT Token validated successfully for user: {User}", 
                    context.Principal?.Identity?.Name ?? "Unknown");
                Log.Information("Token claims: {Claims}", 
                    string.Join(", ", context.Principal?.Claims?.Select(c => $"{c.Type}={c.Value}") ?? new string[0]));
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                Log.Warning("JWT Authentication failed: {Error}", context.Exception.Message);
                Log.Warning("Authorization Header: {AuthHeader}", context.Request.Headers.Authorization.ToString());
                
                // Don't handle the response - let it pass through to downstream service
                context.NoResult();
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                Log.Warning("JWT Challenge triggered - Authentication failed");
                Log.Information("Challenge Error: {Error}", context.Error ?? "No error");
                Log.Information("Challenge ErrorDescription: {ErrorDescription}", context.ErrorDescription ?? "No description");
                
                // Don't handle the response - let it pass through to downstream service
                context.HandleResponse();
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

// Clean up temporary configuration file
try
{
    if (File.Exists(tempConfigPath))
        File.Delete(tempConfigPath);
}
catch (Exception ex)
{
    Log.Warning(ex, "Failed to delete temporary configuration file: {TempConfigPath}", tempConfigPath);
}

app.Run();

static string ResolveEnvironmentVariables(string configContent, IConfiguration configuration)
{
    // Find all ${VAR} patterns and replace them with actual environment variable values
    var pattern = @"\$\{([^}]+)\}";
    return System.Text.RegularExpressions.Regex.Replace(configContent, pattern, match =>
    {
        var varName = match.Groups[1].Value;
        var value = configuration[varName];
        
        if (string.IsNullOrEmpty(value))
        {
            Log.Warning("Environment variable {VarName} not found, using fallback", varName);
            // Provide fallback values for development
            return varName switch
            {
                "USER_SERVICE_HOST" => "localhost",
                "USER_SERVICE_PORT" => "5001",
                "FILE_STORAGE_HOST" => "localhost", 
                "FILE_STORAGE_PORT" => "5240",
                "LEAD_SERVICE_HOST" => "localhost",
                "LEAD_SERVICE_PORT" => "5085",
                "ORDER_SERVICE_HOST" => "localhost",
                "ORDER_SERVICE_PORT" => "5094",
                "PAYMENT_SERVICE_HOST" => "localhost",
                "PAYMENT_SERVICE_PORT" => "5141",
                _ => match.Value // Keep original if no fallback
            };
        }
        
        Log.Information("Resolved {VarName} = {Value}", varName, value);
        return value;
    });
}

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
    
    // Local or hybrid development - use localhost with correct HTTPS port
    return "https://localhost:5001"; // UserService HTTPS port for OpenIddict authority
}
