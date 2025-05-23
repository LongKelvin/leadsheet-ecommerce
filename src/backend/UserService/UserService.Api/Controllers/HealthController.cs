using Microsoft.AspNetCore.Mvc;

using UserService.Application.Services.Interfaces;

namespace UserService.Api.Controllers;

[Route("health")]
[ApiController]
public class HealthController(IHealthCheckService healthCheckService) : ControllerBase
{
    private readonly IHealthCheckService _healthCheckService = healthCheckService;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get()
    {
        var healthStatus = await _healthCheckService.GetHealthStatusAsync();
        if (healthStatus.Status == "Healthy")
        {
            return Ok(healthStatus);
        }
        return StatusCode(503, healthStatus);
    }
}