using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.Commands.CreatePayment;
using PaymentService.Application.Queries.GetPayment;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Enums;

namespace PaymentService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IMediator mediator, ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new payment for an order.
    /// </summary>
    /// <param name="request">The payment creation request.</param>
    /// <returns>Payment creation response with client secret for frontend integration.</returns>
    [HttpPost]
    [AllowAnonymous] // Allow service-to-service calls from OrderService
    [ProducesResponseType(typeof(CreatePaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CreatePaymentResponse>> CreatePayment([FromBody] CreatePaymentRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Creating payment for Order {OrderId} with provider {Provider}",
                request.OrderId,
                request.Provider);

            var command = new CreatePaymentCommand
            {
                OrderId = request.OrderId,
                UserId = request.UserId,
                Provider = Enum.Parse<PaymentProvider>(request.Provider, ignoreCase: true),
                AmountInCents = request.AmountInCents,
                Currency = request.Currency,
                Metadata = request.Metadata
            };

            var response = await _mediator.Send(command);

            _logger.LogInformation(
                "Payment {PaymentId} created successfully for Order {OrderId}",
                response.PaymentId,
                request.OrderId);

            return CreatedAtAction(
                nameof(GetPayment),
                new { id = response.PaymentId },
                response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
        {
            _logger.LogWarning(
                "Payment already exists for Order {OrderId}: {Message}",
                request.OrderId,
                ex.Message);
            return Conflict(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(
                "Invalid payment request for Order {OrderId}: {Message}",
                request.OrderId,
                ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error creating payment for Order {OrderId}",
                request.OrderId);
            return StatusCode(500, new { error = "An error occurred while creating the payment." });
        }
    }

    /// <summary>
    /// Gets payment details by payment ID.
    /// </summary>
    /// <param name="id">The payment ID.</param>
    /// <returns>Payment details.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> GetPayment(Guid id)
    {
        try
        {
            var query = new GetPaymentQuery { PaymentId = id };
            var response = await _mediator.Send(query);

            if (response == null)
            {
                _logger.LogWarning("Payment {PaymentId} not found", id);
                return NotFound(new { error = $"Payment {id} not found." });
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment {PaymentId}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the payment." });
        }
    }

    /// <summary>
    /// Gets payment details by order ID.
    /// </summary>
    /// <param name="orderId">The order ID.</param>
    /// <returns>Payment details.</returns>
    [HttpGet("order/{orderId}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> GetPaymentByOrder(Guid orderId)
    {
        try
        {
            var query = new GetPaymentByOrderQuery { OrderId = orderId };
            var response = await _mediator.Send(query);

            if (response == null)
            {
                _logger.LogWarning("Payment for Order {OrderId} not found", orderId);
                return NotFound(new { error = $"Payment for order {orderId} not found." });
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment for Order {OrderId}", orderId);
            return StatusCode(500, new { error = "An error occurred while retrieving the payment." });
        }
    }

    /// <summary>
    /// Health check endpoint.
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", service = "PaymentService" });
    }
}
