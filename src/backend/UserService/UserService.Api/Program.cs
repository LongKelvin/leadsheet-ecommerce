using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

using OpenIddict.Validation.AspNetCore;

using Serilog;

using UserService.Api.Configs;
using UserService.Api.Middleware;
using UserService.Application;
using UserService.Infrastructure;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.ExternalAuth;
using UserService.Infrastructure.OpenIddict;
using UserService.Infrastructure.Persistence;

// ====================================================================================
// CONFIGURATION & INITIAL SETUP
// ====================================================================================

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Configure BackgroundService to not crash the host when failing
// This allows graceful degradation when infrastructure (RabbitMQ, Redis) is unavailable
builder.Services.Configure<HostOptions>(options =>
{
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore;
});

// MANDATORY: Single-source configuration order
// Configuration providers are applied in order, with later sources overriding earlier ones
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddUserSecrets<Program>(optional: builder.Environment.IsDevelopment())
    .AddEnvironmentVariables();

// ====================================================================================
// SERVICE REGISTRATION (Dependency Injection)
// ====================================================================================

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplicationServices(builder.Configuration);

// Config client secret middle-ware for OpenIddict
builder.Services.AddSingleton<ILogger<OpenIddictClientSecretMiddleware>>(provider =>
    provider.GetRequiredService<ILoggerFactory>().CreateLogger<OpenIddictClientSecretMiddleware>());

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
})
// External login with Google
.AddExternalAuthentication(builder.Configuration);

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SelfOrAdmin", policy =>
        policy.RequireAssertion(context =>
            context.User.HasClaim("sub", context.Resource!.ToString()!) ||
            context.User.IsInRole("Admin")));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiConfigure();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policyBuilder =>
    {
        policyBuilder.WithOrigins("http://localhost:4200")
                     .AllowAnyHeader()
                     .AllowAnyMethod()
                     .AllowCredentials();
    });
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    // SameSite.None and SecurePolicy.Always are needed for external OAuth providers.
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.MinimumSameSitePolicy = SameSiteMode.None;
    options.Secure = CookieSecurePolicy.Always;
});

// MANDATORY: ForwardedHeaders for Azure Container Apps (TLS Termination at Edge)
// OpenIddict requires HTTPS, but internal communication is HTTP.
// X-Forwarded-Proto allows ASP.NET Core to reconstruct HTTPS context.
// X-Forwarded-Host is required for Google OAuth redirect URI generation through APIM.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Read from configuration (can be overridden by environment variables)
    var forwardedHeadersConfig = builder.Configuration.GetValue<string>("ForwardedHeaders__ForwardedHeaders");
    
    if (!string.IsNullOrEmpty(forwardedHeadersConfig))
    {
        var headers = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.None;
        foreach (var header in forwardedHeadersConfig.Split(','))
        {
            if (Enum.TryParse<Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders>(header.Trim(), out var parsedHeader))
            {
                headers |= parsedHeader;
            }
        }
        options.ForwardedHeaders = headers;
    }
    else
    {
        // Default for Azure Container Apps
        options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto | 
                                   Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost;
    }
    
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// ====================================================================================
// BUILD & CONFIGURE HTTP PIPELINE
// ====================================================================================

var app = builder.Build();

// --- Conditional Startup Tasks ---
// --- Database Seed and Migration ---
if (app.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    await dbContext.Database.MigrateAsync();
}

if (app.Configuration.GetValue<bool>("AllowSeedDataAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

// Seed OpenIddict clients required for authentication.
using (var scope = app.Services.CreateScope())
{
    await ApplicationDescriptor.SeedClientsAsync(scope.ServiceProvider);
}

// --- Development-Specific Configuration ---
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
    // Redirect root to Swagger for easier testing.
    app.MapGet("/", ctx =>
    {
        ctx.Response.Redirect("/swagger");
        return Task.CompletedTask;
    });
}

// --- Middle ware Pipeline ---
// The order here is critical for security and functionality.
// MANDATORY: UseForwardedHeaders MUST come before UseHttpsRedirection
app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AllowAngularApp");
app.UseCookiePolicy();
app.UseSession();

// Enable custom middle-ware for OpenIddict client-secret
app.UseClientSecretMiddleware();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ====================================================================================
// RUN APPLICATION
// ====================================================================================

await app.RunAsync();
