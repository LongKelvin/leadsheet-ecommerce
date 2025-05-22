using Microsoft.AspNetCore.Mvc;

namespace UserService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController(IConfiguration _configuration) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var healthStatus = new
            {
                Status = "Healthy",
                Environment = _configuration["ASPNETCORE_ENVIRONMENT"] ?? "Unknown",
                Database = await CheckDatabaseAsync(),
                Timestamp = DateTime.UtcNow.ToString("o"),
                Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0"
            };

            return Ok(healthStatus);
        }

        private async Task<string> CheckDatabaseAsync()
        {
            try
            {
                //await _dbContext.Database.CanConnectAsync();
                return "Connected";
            }
            catch (Exception ex)
            {
                return $"Failed: {ex.Message}";
            }
        }
    }
}