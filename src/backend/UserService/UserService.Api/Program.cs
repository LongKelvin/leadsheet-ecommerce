using DotNetEnv;

using Microsoft.EntityFrameworkCore;

using OpenIddict.Validation.AspNetCore;

using UserService.Application;
using UserService.Infrastructure;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.OpenIddict;
using UserService.Infrastructure.Persistence;

var rootPath = Directory.GetParent(Directory.GetCurrentDirectory())!.FullName;
var envPath = Path.Combine(rootPath, ".env");
Env.Load(envPath); // Load early

var builder = WebApplication.CreateBuilder(args);

// Add env vars
builder.Configuration.AddEnvironmentVariables();

// Manually load connection string into configuration
var connectionString = Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not set in the environment.");
}
builder.Configuration["ConnectionStrings:UserDbContext"] = connectionString;

// Add Infrastructure (Identity + OpenIddict + DB context)
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SelfOrAdmin", policy =>
        policy.RequireAssertion(context =>
            context.User.HasClaim("sub", context.Resource!.ToString()!) ||
            context.User.IsInRole("Admin")));
});

// Add authentication middleware
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
});

// Register application services
builder.Services.AddApplicationServices();

// App-specific services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Add Swagger config
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "ApplicationUser Service API";
    config.Version = "v1";

    config.AddSecurity("Bearer", Enumerable.Empty<string>(), new NSwag.OpenApiSecurityScheme
    {
        Type = NSwag.OpenApiSecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter 'Bearer <your_token>' to authenticate requests."
    });

    // Apply to ALL operations (not just those with [Authorize])
    config.OperationProcessors.Add(
        new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
});

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("AllowMigrateDbAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    await dbContext.Database.MigrateAsync(); // async migration
}

if (builder.Configuration.GetValue<bool>("AllowSeedDataAtStartUp"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

// HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
    app.MapGet("/", ctx =>
    {
        ctx.Response.Redirect("/swagger");
        return Task.CompletedTask;
    });
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    await ApplicationDescriptor.SeedClientsAsync(scope.ServiceProvider);
}

await app.RunAsync();
