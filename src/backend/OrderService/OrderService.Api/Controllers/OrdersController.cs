using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OrderService.Api.Models;
using OrderService.Application.Commands.CompleteOrder;
using OrderService.Application.Commands.CreateOrder;
using OrderService.Application.Commands.FailOrder;
using OrderService.Application.Commands.ResendDelivery;
using OrderService.Application.DTOs;
using OrderService.Application.Queries.GetOrderById;
using OrderService.Application.Queries.GetUserOrders;

namespace OrderService.Api.Controllers;

/// <summary>
/// Orders API controller. Handles order creation, retrieval, completion, and failure.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiExplorerSettings(GroupName = "orders")]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IMediator mediator, ILogger<OrdersController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Create a new order for a lead sheet.
    /// </summary>
    /// <param name="request">Order creation details</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created order ID</returns>
    /// <response code="201">Order created successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="409">User account already exists - should sign in instead of guest checkout</response>
    /// <response code="500">Internal server error</response>
    [HttpPost]
    [ProducesResponseType(typeof(CreateOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Extract userId from claims (null for anonymous users)
            Guid? userId = null;
            if (!request.IsAnonymousUser && User.Identity?.IsAuthenticated == true)
            {
                // Try multiple claim types: NameIdentifier (standard .NET), sub (JWT standard), or userId
                var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) 
                                  ?? User.FindFirst("sub") 
                                  ?? User.FindFirst("userId");
                if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var parsedUserId))
                {
                    userId = parsedUserId;
                }
            }

            var command = new CreateOrderCommand
            {
                UserId = userId,
                LeadSheetId = request.LeadSheetId,
                Price = request.Price,
                Currency = request.Currency,
                UserEmail = request.UserEmail,
                UserFullName = request.UserFullName,
                IsAnonymousUser = request.IsAnonymousUser
            };

            var response = await _mediator.Send(command, cancellationToken);

            _logger.LogInformation(
                "Order {OrderId} created successfully for user {UserId} (anonymous: {IsAnonymous}), clientSecret: {HasClientSecret}",
                response.OrderId, userId, request.IsAnonymousUser, response.ClientSecret != null);

            return CreatedAtAction(
                nameof(GetOrderById),
                new { id = response.OrderId },
                response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists") && ex.Message.Contains("sign in"))
        {
            // User account already exists - return 409 Conflict for frontend to redirect to login
            _logger.LogWarning(ex, "Guest checkout failed - user account already exists for email in request");
            return Conflict(new
            {
                error = ex.Message,
                email = request.UserEmail,
                requiresLogin = true,
                message = "An account with this email already exists. Please sign in to complete your purchase."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create order for leadsheet {LeadSheetId}", request.LeadSheetId);
            return StatusCode(500, new { error = "Failed to create order", message = ex.Message });
        }
    }

    /// <summary>
    /// Get order details by ID.
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order details</returns>
    /// <response code="200">Order found</response>
    /// <response code="404">Order not found</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetOrderByIdQuery { OrderId = id };
        var order = await _mediator.Send(query, cancellationToken);

        if (order == null)
        {
            _logger.LogWarning("Order {OrderId} not found", id);
            return NotFound(new { error = "Order not found", orderId = id });
        }

        return Ok(order);
    }

    /// <summary>
    /// Get paginated orders for a user.
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of orders</returns>
    /// <response code="200">Orders retrieved successfully</response>
    /// <response code="400">Invalid pagination parameters</response>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(typeof(PagedResultDto<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUserOrders(
        Guid userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return BadRequest(new { error = "Page must be greater than 0" });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new { error = "PageSize must be between 1 and 100" });
        }

        var query = new GetUserOrdersQuery
        {
            UserId = userId,
            Page = page,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Mark an order as completed with delivery file details.
    /// This endpoint is typically called by FileStorageService after file preparation.
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="request">Completion details with delivery file info</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Order completed successfully</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="404">Order not found</response>
    [HttpPost("{id}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteOrder(
        Guid id,
        [FromBody] CompleteOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CompleteOrderCommand
            {
                OrderId = id,
                DeliveryFileId = request.DeliveryFileId,
                DeliveryFileUrl = request.DeliveryFileUrl,
                DeliveryFileExpiresAt = request.DeliveryFileExpiresAt
            };

            _ = await _mediator.Send(command, cancellationToken);

            _logger.LogInformation("Order {OrderId} marked as completed", id);

            return NoContent();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            _logger.LogWarning("Order {OrderId} not found for completion", id);
            return NotFound(new { error = "Order not found", orderId = id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to complete order {OrderId}", id);
            return StatusCode(500, new { error = "Failed to complete order", message = ex.Message });
        }
    }

    /// <summary>
    /// Mark an order as failed with a reason.
    /// This endpoint is typically called when order processing encounters an error.
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="request">Failure details</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Order marked as failed</response>
    /// <response code="400">Invalid request data</response>
    /// <response code="404">Order not found</response>
    [HttpPost("{id}/fail")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FailOrder(
        Guid id,
        [FromBody] FailOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new FailOrderCommand
            {
                OrderId = id,
                FailureReason = request.FailureReason
            };

            _ = await _mediator.Send(command, cancellationToken);

            _logger.LogWarning("Order {OrderId} marked as failed: {Reason}", id, request.FailureReason);

            return NoContent();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            _logger.LogWarning("Order {OrderId} not found for failure marking", id);
            return NotFound(new { error = "Order not found", orderId = id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mark order {OrderId} as failed", id);
            return StatusCode(500, new { error = "Failed to mark order as failed", message = ex.Message });
        }
    }

    /// <summary>
    /// Resend download links for a paid order.
    /// Regenerates delivery tokens and triggers email notification.
    /// Rate limited to prevent abuse.
    /// </summary>
    /// <param name="id">Order ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success message</returns>
    /// <response code="200">Resend initiated successfully</response>
    /// <response code="400">Invalid order status</response>
    /// <response code="401">Not authenticated</response>
    /// <response code="403">Not authorized to resend for this order</response>
    /// <response code="404">Order not found</response>
    /// <response code="429">Rate limit exceeded</response>
    [HttpPost("{id}/resend-download-links")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendDownloadLinks(
        Guid id,
        CancellationToken cancellationToken)
    {
        // Get authenticated user ID
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
                          ?? User.FindFirst("sub")
                          ?? User.FindFirst("userId");

        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { error = "User ID not found in token" });
        }

        var command = new ResendDeliveryCommand
        {
            OrderId = id,
            UserId = userId
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return result.ErrorType switch
            {
                ResendDeliveryErrorType.NotFound => NotFound(new { error = result.ErrorMessage }),
                ResendDeliveryErrorType.Unauthorized => Forbid(),
                ResendDeliveryErrorType.InvalidStatus => BadRequest(new { error = result.ErrorMessage }),
                ResendDeliveryErrorType.RateLimited => StatusCode(StatusCodes.Status429TooManyRequests, new { error = result.ErrorMessage }),
                _ => BadRequest(new { error = result.ErrorMessage })
            };
        }

        _logger.LogInformation("Resend download links initiated for Order {OrderId}", id);

        return Ok(new
        {
            message = "Download links have been sent to your email",
            orderId = id
        });
    }
}
