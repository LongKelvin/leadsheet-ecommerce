using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace LeadService.Api.Controllers;

[Route("api/health")]
[ApiController]
[ApiExplorerSettings(GroupName = "leadsheets")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Basic health check endpoint
    /// </summary>
    /// <returns>Health status</returns>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> GetHealth()
    {
        return Ok(new 
        { 
            status = "healthy",
            service = "LeadService",
            timestamp = DateTime.UtcNow,
            version = "1.0.0"
        });
    }

    /// <summary>
    /// Detailed health check with dependencies
    /// </summary>
    /// <returns>Detailed health status</returns>
    [HttpGet("detailed")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> GetDetailedHealth()
    {
        // In a real implementation, you'd check database connectivity, 
        // external services, etc.
        return Ok(new 
        { 
            status = "healthy",
            service = "LeadService",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            dependencies = new 
            {
                database = "connected",
                fileStorage = "available",
                messageQueue = "connected"
            }
        });
    }
}