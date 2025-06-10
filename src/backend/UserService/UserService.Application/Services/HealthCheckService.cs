//using System.Reflection;

//using Microsoft.Extensions.Configuration;
//using Microsoft.Extensions.Logging;

//using UserService.Application.Dtos;
//using UserService.Application.Interfaces;
//using UserService.Infrastructure.Persistence;

//namespace UserService.Application.Services
//{
//    public class HealthCheckService(UserDbContext dbContext,
//        IConfiguration configuration,
//        ILogger<HealthCheckService> logger) : IHealthCheckService
//    {
//        private readonly UserDbContext _dbContext = dbContext;
//        private readonly IConfiguration _configuration = configuration;
//        private readonly ILogger<HealthCheckService> _logger = logger;

//        public async Task<HealthStatusDto> GetHealthStatusAsync()
//        {
//            bool isDbHealthy;
//            string dbStatus;

//            try
//            {
//                isDbHealthy = await _dbContext.Database.CanConnectAsync();
//                dbStatus = isDbHealthy ? "Connected" : "Disconnected";
//                _logger.LogInformation("Database health check: {Status}", dbStatus);
//            }
//            catch (Exception ex)
//            {
//                isDbHealthy = false;
//                dbStatus = "Error";
//                _logger.LogError(ex, "Database health check failed");
//            }

//            var status = isDbHealthy ? "Healthy" : "Unhealthy";
//            var environment = _configuration["ASPNETCORE_ENVIRONMENT"] ?? "Unknown";
//            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
//            var timestamp = DateTime.UtcNow.ToString("o");

//            return new HealthStatusDto(status, environment, dbStatus, timestamp, version);
//        }
//    }
//}
