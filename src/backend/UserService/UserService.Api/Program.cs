using Microsoft.EntityFrameworkCore;

using OpenIddict.Validation.AspNetCore;

using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.Extensions;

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

// Load .env file early to ensure configurations are available for service registration.
//var rootPath = Directory.GetParent(Directory.GetCurrentDirectory())!.FullName;
//var envPath = Path.Combine(rootPath, ".env");
//Env.Load(envPath);

EnvLoader.LoadEnvFromSolutionRoot();

builder.Configuration.AddEnvironmentVariables();

// Manually bind the connection string to fail fast if it's missing.
var connectionString = PostgresConnectionStringBuilder.BuildPostgresConnection(
              Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
              Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
              Environment.GetEnvironmentVariable("USER_DB_NAME")!,
              Environment.GetEnvironmentVariable("POSTGRES_USER")!,
              Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
          );

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not set.");
}
builder.Configuration["ConnectionStrings:UserDbContext"] = connectionString;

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
