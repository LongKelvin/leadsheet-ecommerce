using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Repositories;
using LeadService.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/leadsheets/{leadSheetId:guid}/pricing")]
[Produces("application/json")]
[Authorize]
public class LeadSheetPricingController : ControllerBase
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILeadSheetPricingRepository _pricingRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly ILogger<LeadSheetPricingController> _logger;

    public LeadSheetPricingController(
        ILeadSheetRepository leadSheetRepository,
        ILeadSheetPricingRepository pricingRepository,
        ICurrencyRepository currencyRepository,
        ILogger<LeadSheetPricingController> logger)
    {
        _leadSheetRepository = leadSheetRepository ?? throw new ArgumentNullException(nameof(leadSheetRepository));
        _pricingRepository = pricingRepository ?? throw new ArgumentNullException(nameof(pricingRepository));
        _currencyRepository = currencyRepository ?? throw new ArgumentNullException(nameof(currencyRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Get all pricing entries for a leadsheet
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="includeInactive">Include inactive pricing entries</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of pricing entries</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<LeadSheetPricingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<LeadSheetPricingDto>>> GetLeadSheetPricing(
        Guid leadSheetId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving pricing for leadsheet {LeadSheetId}", leadSheetId);

            // Verify leadsheet exists
            var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
            if (leadSheet == null)
            {
                return NotFound($"LeadSheet with ID {leadSheetId} not found");
            }

            // Check authorization - only owner can see all pricing entries
            var userId = GetCurrentUserId();
            if (leadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to view pricing for this leadsheet");
            }

            // Get pricing entries
            var pricingEntries = await _pricingRepository.GetByLeadSheetIdAsync(leadSheetId, cancellationToken);
            
            if (!includeInactive)
            {
                pricingEntries = pricingEntries.Where(p => p.IsActive).ToList();
            }

            var pricingDtos = pricingEntries.Select(LeadSheetPricingMapper.ToDto);
            
            _logger.LogInformation("Retrieved {Count} pricing entries for leadsheet {LeadSheetId}", 
                pricingDtos.Count(), leadSheetId);
            
            return Ok(pricingDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pricing for leadsheet {LeadSheetId}", leadSheetId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while retrieving pricing information");
        }
    }

    /// <summary>
    /// Get current active pricing for a leadsheet
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Current pricing information</returns>
    [HttpGet("current")]
    [AllowAnonymous] // Allow public access to current pricing
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> GetCurrentPricing(
        Guid leadSheetId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving current pricing for leadsheet {LeadSheetId}", leadSheetId);

            // Verify leadsheet exists
            var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
            if (leadSheet == null)
            {
                return NotFound($"LeadSheet with ID {leadSheetId} not found");
            }

            // Get current active pricing
            var currentPricing = await _pricingRepository.GetCurrentPricingAsync(leadSheetId, cancellationToken);
            if (currentPricing == null)
            {
                return NotFound($"No active pricing found for leadsheet {leadSheetId}");
            }

            var pricingDto = LeadSheetPricingMapper.ToDto(currentPricing);
            return Ok(pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current pricing for leadsheet {LeadSheetId}", leadSheetId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while retrieving current pricing");
        }
    }

    /// <summary>
    /// Create new pricing for a leadsheet
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="request">Pricing creation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created pricing</returns>
    [HttpPost]
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> CreatePricing(
        Guid leadSheetId,
        [FromBody] CreateLeadSheetPricingRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating pricing for leadsheet {LeadSheetId}", leadSheetId);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify leadsheet exists and check ownership
            var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
            if (leadSheet == null)
            {
                return NotFound($"LeadSheet with ID {leadSheetId} not found");
            }

            var userId = GetCurrentUserId();
            if (leadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to create pricing for this leadsheet");
            }

            // Verify currency exists
            var currency = await _currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken);
            if (currency == null)
            {
                return BadRequest($"Currency with ID {request.CurrencyId} not found");
            }

            // Create pricing entity
            var pricing = Domain.Entities.LeadSheetPricing.Create(
                leadSheetId,
                request.BasePrice,
                currency,
                request.EffectiveFrom,
                request.EffectiveUntil);

            // Apply discount if specified
            if (request.DiscountPercentage > 0)
            {
                pricing.SetDiscount(
                    request.DiscountPercentage,
                    request.DiscountStartDate,
                    request.DiscountEndDate);
            }

            // Save to repository
            await _pricingRepository.AddAsync(pricing, cancellationToken);

            _logger.LogInformation("Pricing created successfully for leadsheet {LeadSheetId} with ID: {PricingId}", 
                leadSheetId, pricing.Id);

            var pricingDto = LeadSheetPricingMapper.ToDto(pricing);
            return CreatedAtAction(
                nameof(GetPricingById),
                new { leadSheetId = leadSheetId, pricingId = pricing.Id },
                pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating pricing for leadsheet {LeadSheetId}", leadSheetId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while creating the pricing");
        }
    }

    /// <summary>
    /// Get specific pricing entry by ID
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="pricingId">Pricing ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Pricing details</returns>
    [HttpGet("{pricingId:guid}")]
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> GetPricingById(
        Guid leadSheetId,
        Guid pricingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);

            // Verify leadsheet exists
            var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
            if (leadSheet == null)
            {
                return NotFound($"LeadSheet with ID {leadSheetId} not found");
            }

            // Get pricing entry
            var pricing = await _pricingRepository.GetByIdAsync(pricingId, cancellationToken);
            if (pricing == null || pricing.LeadSheetId != leadSheetId)
            {
                return NotFound($"Pricing with ID {pricingId} not found for leadsheet {leadSheetId}");
            }

            // Check authorization - only owner can see specific pricing entries
            var userId = GetCurrentUserId();
            if (leadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to view this pricing information");
            }

            var pricingDto = LeadSheetPricingMapper.ToDto(pricing);
            return Ok(pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while retrieving the pricing information");
        }
    }

    /// <summary>
    /// Update pricing entry
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="pricingId">Pricing ID</param>
    /// <param name="request">Pricing update request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated pricing</returns>
    [HttpPut("{pricingId:guid}")]
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> UpdatePricing(
        Guid leadSheetId,
        Guid pricingId,
        [FromBody] UpdateLeadSheetPricingRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Updating pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify leadsheet exists and check ownership
            var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
            if (leadSheet == null)
            {
                return NotFound($"LeadSheet with ID {leadSheetId} not found");
            }

            var userId = GetCurrentUserId();
            if (leadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to update pricing for this leadsheet");
            }

            // Get existing pricing
            var pricing = await _pricingRepository.GetByIdAsync(pricingId, cancellationToken);
            if (pricing == null || pricing.LeadSheetId != leadSheetId)
            {
                return NotFound($"Pricing with ID {pricingId} not found for leadsheet {leadSheetId}");
            }

            // Update base price if specified
            if (request.BasePrice.HasValue)
            {
                pricing.UpdateBasePrice(request.BasePrice.Value);
            }

            // Update discount if specified
            if (request.DiscountPercentage.HasValue)
            {
                if (request.DiscountPercentage.Value > 0)
                {
                    pricing.SetDiscount(
                        request.DiscountPercentage.Value,
                        request.DiscountStartDate,
                        request.DiscountEndDate);
                }
                else
                {
                    pricing.ClearDiscount();
                }
            }

            // Update effective period if specified
            if (request.EffectiveFrom.HasValue)
            {
                pricing.UpdateEffectivePeriod(request.EffectiveFrom.Value, request.EffectiveUntil);
            }

            // Update status if specified
            if (request.IsActive.HasValue)
            {
                if (request.IsActive.Value && !pricing.IsActive)
                {
                    pricing.Activate();
                }
                else if (!request.IsActive.Value && pricing.IsActive)
                {
                    pricing.Deactivate();
                }
            }

            // Save changes
            await _pricingRepository.UpdateAsync(pricing, cancellationToken);

            _logger.LogInformation("Pricing updated successfully for ID: {PricingId}", pricing.Id);

            var pricingDto = LeadSheetPricingMapper.ToDto(pricing);
            return Ok(pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while updating the pricing");
        }
    }

    /// <summary>
    /// Apply discount to pricing
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="pricingId">Pricing ID</param>
    /// <param name="request">Discount request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated pricing with discount</returns>
    [HttpPost("{pricingId:guid}/discount")]
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> ApplyDiscount(
        Guid leadSheetId,
        Guid pricingId,
        [FromBody] ApplyDiscountRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Applying discount to pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Verify ownership and get pricing
            var result = await ValidateOwnershipAndGetPricing(leadSheetId, pricingId, cancellationToken);
            if (result.ActionResult != null) return result.ActionResult;

            var pricing = result.Pricing!;

            // Apply discount
            pricing.SetDiscount(
                request.DiscountPercentage,
                request.StartDate,
                request.EndDate);

            // Save changes
            await _pricingRepository.UpdateAsync(pricing, cancellationToken);

            _logger.LogInformation("Discount applied successfully to pricing {PricingId}", pricing.Id);

            var pricingDto = LeadSheetPricingMapper.ToDto(pricing);
            return Ok(pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying discount to pricing {PricingId}", pricingId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while applying the discount");
        }
    }

    /// <summary>
    /// Remove discount from pricing
    /// </summary>
    /// <param name="leadSheetId">LeadSheet ID</param>
    /// <param name="pricingId">Pricing ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated pricing without discount</returns>
    [HttpDelete("{pricingId:guid}/discount")]
    [ProducesResponseType(typeof(LeadSheetPricingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LeadSheetPricingDto>> RemoveDiscount(
        Guid leadSheetId,
        Guid pricingId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Removing discount from pricing {PricingId} for leadsheet {LeadSheetId}", 
                pricingId, leadSheetId);

            // Verify ownership and get pricing
            var result = await ValidateOwnershipAndGetPricing(leadSheetId, pricingId, cancellationToken);
            if (result.ActionResult != null) return result.ActionResult;

            var pricing = result.Pricing!;

            // Remove discount
            pricing.ClearDiscount();

            // Save changes
            await _pricingRepository.UpdateAsync(pricing, cancellationToken);

            _logger.LogInformation("Discount removed successfully from pricing {PricingId}", pricing.Id);

            var pricingDto = LeadSheetPricingMapper.ToDto(pricing);
            return Ok(pricingDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing discount from pricing {PricingId}", pricingId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while removing the discount");
        }
    }

    private async Task<(ActionResult? ActionResult, Domain.Entities.LeadSheetPricing? Pricing)> ValidateOwnershipAndGetPricing(
        Guid leadSheetId, 
        Guid pricingId, 
        CancellationToken cancellationToken)
    {
        // Verify leadsheet exists and check ownership
        var leadSheet = await _leadSheetRepository.GetByIdAsync(leadSheetId, cancellationToken);
        if (leadSheet == null)
        {
            return (NotFound($"LeadSheet with ID {leadSheetId} not found"), null);
        }

        var userId = GetCurrentUserId();
        if (leadSheet.CreatedBy != userId)
        {
            return (Forbid("You don't have permission to modify pricing for this leadsheet"), null);
        }

        // Get pricing entry
        var pricing = await _pricingRepository.GetByIdAsync(pricingId, cancellationToken);
        if (pricing == null || pricing.LeadSheetId != leadSheetId)
        {
            return (NotFound($"Pricing with ID {pricingId} not found for leadsheet {leadSheetId}"), null);
        }

        return (null, pricing);
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }
        return Guid.Empty;
    }
}

// Request DTOs for pricing operations
public class CreateLeadSheetPricingRequest
{
    /// <summary>
    /// Base price for the leadsheet
    /// </summary>
    [Required]
    [Range(0, double.MaxValue, ErrorMessage = "Base price must be non-negative")]
    public decimal BasePrice { get; set; }

    /// <summary>
    /// Currency ID for the pricing
    /// </summary>
    [Required]
    public Guid CurrencyId { get; set; }

    /// <summary>
    /// When this pricing becomes effective
    /// </summary>
    public DateTime? EffectiveFrom { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this pricing expires (optional)
    /// </summary>
    public DateTime? EffectiveUntil { get; set; }

    /// <summary>
    /// Initial discount percentage (optional)
    /// </summary>
    [Range(0, 100)]
    public decimal DiscountPercentage { get; set; } = 0;

    /// <summary>
    /// Discount start date (optional)
    /// </summary>
    public DateTime? DiscountStartDate { get; set; }

    /// <summary>
    /// Discount end date (optional)
    /// </summary>
    public DateTime? DiscountEndDate { get; set; }
}

public class UpdateLeadSheetPricingRequest
{
    /// <summary>
    /// Updated base price (optional)
    /// </summary>
    [Range(0, double.MaxValue, ErrorMessage = "Base price must be non-negative")]
    public decimal? BasePrice { get; set; }

    /// <summary>
    /// Updated discount percentage (optional)
    /// </summary>
    [Range(0, 100)]
    public decimal? DiscountPercentage { get; set; }

    /// <summary>
    /// Updated discount start date (optional)
    /// </summary>
    public DateTime? DiscountStartDate { get; set; }

    /// <summary>
    /// Updated discount end date (optional)
    /// </summary>
    public DateTime? DiscountEndDate { get; set; }

    /// <summary>
    /// Updated effective start date (optional)
    /// </summary>
    public DateTime? EffectiveFrom { get; set; }

    /// <summary>
    /// Updated effective end date (optional)
    /// </summary>
    public DateTime? EffectiveUntil { get; set; }

    /// <summary>
    /// Updated active status (optional)
    /// </summary>
    public bool? IsActive { get; set; }
}

public class ApplyDiscountRequest
{
    /// <summary>
    /// Discount percentage to apply
    /// </summary>
    [Required]
    [Range(0.01, 100, ErrorMessage = "Discount percentage must be between 0.01 and 100")]
    public decimal DiscountPercentage { get; set; }

    /// <summary>
    /// Discount start date (optional, defaults to now)
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Discount end date (optional)
    /// </summary>
    public DateTime? EndDate { get; set; }
}