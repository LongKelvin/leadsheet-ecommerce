using FileStorageService.Application;
using FileStorageService.Infrastructure.Configuration;

using FluentValidation;
using FluentValidation.AspNetCore;

using Serilog;

using Shared.Infrastructure.Configurations;

var builder = WebApplication.CreateBuilder(args);

// Load environment variables from the solution root directory
EnvLoader.LoadEnvFromSolutionRoot();
builder.Configuration.AddEnvironmentVariables();

// Logging
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "FileStorageService API", Version = "v1" });
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "FileStorageService.Api.xml"));
});
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer();
builder.Services.AddAuthorization();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Register Application and Infrastructure dependencies
builder.Services.AddApplication(builder.Configuration); // Extension method from Application layer
builder.Services.AddInfrastructure(builder.Configuration); // Extension from Infrastructure layer

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok("Healthy"));

await app.RunAsync();
