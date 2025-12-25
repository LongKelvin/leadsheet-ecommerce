using FileDeliveryService.Application.Handlers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FileDeliveryService.Api.Controllers;

/// <summary>
/// Controller for secure file downloads.
/// Implements proxy download pattern - never exposes raw presigned URLs.
/// </summary>
[ApiController]
[Route("api/downloads")]
public class DownloadsController : ControllerBase
{
    private readonly DownloadRequestHandler _downloadHandler;
    private readonly ILogger<DownloadsController> _logger;

    public DownloadsController(
        DownloadRequestHandler downloadHandler,
        ILogger<DownloadsController> logger)
    {
        _downloadHandler = downloadHandler;
        _logger = logger;
    }

    /// <summary>
    /// Download a purchased file using a secure token.
    /// Validates token, checks expiration, and redirects to short-lived presigned URL.
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="token">The secure download token</param>
    [HttpGet("order/{orderId:guid}/{token}")]
    [AllowAnonymous] // Token-based auth, no JWT required
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Download(Guid orderId, string token)
    {
        _logger.LogInformation(
            "Download request received for Order {OrderId}",
            orderId);

        // Get authenticated user email if available
        string? authenticatedEmail = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            authenticatedEmail = User.FindFirst("email")?.Value ??
                                 User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        }

        var result = await _downloadHandler.ProcessDownloadAsync(
            orderId,
            token,
            authenticatedEmail);

        if (!result.IsSuccess)
        {
            return result.ErrorType switch
            {
                DownloadErrorType.NotFound => NotFound(new { error = result.Error }),
                DownloadErrorType.Expired => StatusCode(StatusCodes.Status410Gone, new { error = result.Error }),
                DownloadErrorType.Unauthorized => Forbid(),
                _ => BadRequest(new { error = result.Error })
            };
        }

        _logger.LogInformation(
            "Redirecting download for Order {OrderId} to presigned URL",
            orderId);

        // 302 redirect to short-lived presigned URL
        return Redirect(result.RedirectUrl!);
    }

    /// <summary>
    /// Get download link information without downloading.
    /// Useful for checking token validity.
    /// </summary>
    [HttpHead("order/{orderId:guid}/{token}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> CheckDownload(Guid orderId, string token)
    {
        var result = await _downloadHandler.ProcessDownloadAsync(
            orderId,
            token,
            authenticatedUserEmail: null);

        // Don't record download for HEAD requests
        if (!result.IsSuccess)
        {
            return result.ErrorType switch
            {
                DownloadErrorType.NotFound => NotFound(),
                DownloadErrorType.Expired => StatusCode(StatusCodes.Status410Gone),
                DownloadErrorType.Unauthorized => Forbid(),
                _ => BadRequest()
            };
        }

        return Ok();
    }
}
