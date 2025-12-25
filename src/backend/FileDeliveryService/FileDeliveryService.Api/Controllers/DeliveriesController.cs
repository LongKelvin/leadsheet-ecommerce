using FileDeliveryService.Application.Handlers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FileDeliveryService.Api.Controllers;

/// <summary>
/// Controller for delivery management operations.
/// </summary>
[ApiController]
[Route("api/deliveries")]
[Authorize]
public class DeliveriesController : ControllerBase
{
    private readonly ResendDeliveryHandler _resendHandler;
    private readonly ILogger<DeliveriesController> _logger;

    public DeliveriesController(
        ResendDeliveryHandler resendHandler,
        ILogger<DeliveriesController> logger)
    {
        _resendHandler = resendHandler;
        _logger = logger;
    }

    /// <summary>
    /// Resend download links for an order.
    /// Regenerates tokens and triggers email notification.
    /// </summary>
    [HttpPost("orders/{orderId:guid}/resend")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendDelivery(Guid orderId)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        _logger.LogInformation(
            "Resend delivery request for Order {OrderId} by User {UserId}",
            orderId, userId);

        var result = await _resendHandler.ResendAsync(orderId, userId.Value);

        if (!result.IsSuccess)
        {
            return result.ErrorType switch
            {
                ResendErrorType.NotFound => NotFound(new { error = result.Error }),
                ResendErrorType.Unauthorized => Forbid(),
                ResendErrorType.RateLimited => StatusCode(StatusCodes.Status429TooManyRequests, new { error = result.Error }),
                _ => BadRequest(new { error = result.Error })
            };
        }

        _logger.LogInformation(
            "Resend delivery completed for Order {OrderId}",
            orderId);

        return Ok(new
        {
            message = "Download links have been resent to your email",
            orderId
        });
    }

    private Guid? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                          User.FindFirst("sub")?.Value;

        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
