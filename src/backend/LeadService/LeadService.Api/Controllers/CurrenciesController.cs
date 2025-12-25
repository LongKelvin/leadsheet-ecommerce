using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiExplorerSettings(GroupName = "referencedata")]
public class CurrenciesController : ControllerBase
{
    private readonly ICurrencyRepository _currencyRepository;
    private readonly ILogger<CurrenciesController> _logger;

    public CurrenciesController(
        ICurrencyRepository currencyRepository,
        ILogger<CurrenciesController> logger)
    {
        _currencyRepository = currencyRepository ?? throw new ArgumentNullException(nameof(currencyRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Get all currencies with optional filtering
    /// </summary>
    /// <param name="includeInactive">Include inactive currencies in results</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of currencies</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CurrencyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<CurrencyDto>>> GetCurrencies(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving currencies. IncludeInactive: {IncludeInactive}", includeInactive);

            var currencies = await _currencyRepository.GetAllCurrenciesAsync(includeInactive, cancellationToken);
            var currencyDtos = currencies.Select(CurrencyMapper.ToDto);
            
            _logger.LogInformation("Retrieved {Count} currencies", currencyDtos.Count());
            return Ok(currencyDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving currencies");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving currencies");
        }
    }

    /// <summary>
    /// Get currency by ID
    /// </summary>
    /// <param name="id">Currency ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Currency details</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CurrencyDto>> GetCurrency(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving currency with ID: {CurrencyId}", id);

            var currency = await _currencyRepository.GetByIdAsync(id, cancellationToken);
            if (currency == null)
            {
                _logger.LogWarning("Currency not found with ID: {CurrencyId}", id);
                return NotFound($"Currency with ID {id} not found");
            }

            var currencyDto = CurrencyMapper.ToDto(currency);
            return Ok(currencyDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving currency with ID: {CurrencyId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the currency");
        }
    }

    /// <summary>
    /// Get currency by ISO code
    /// </summary>
    /// <param name="code">Currency ISO code (e.g., USD, EUR, VND)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Currency details</returns>
    [HttpGet("code/{code}")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CurrencyDto>> GetCurrencyByCode(
        string code,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving currency with code: {CurrencyCode}", code);

            var currency = await _currencyRepository.GetByCodeAsync(code, cancellationToken);
            if (currency == null)
            {
                _logger.LogWarning("Currency not found with code: {CurrencyCode}", code);
                return NotFound($"Currency with code {code} not found");
            }

            var currencyDto = CurrencyMapper.ToDto(currency);
            return Ok(currencyDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving currency with code: {CurrencyCode}", code);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the currency");
        }
    }

    /// <summary>
    /// Create a new currency (Admin only)
    /// </summary>
    /// <param name="request">Currency creation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created currency</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CurrencyDto>> CreateCurrency(
        [FromBody] CreateCurrencyRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating currency with code: {CurrencyCode}", request.Code);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Check if currency already exists
            var existingCurrency = await _currencyRepository.GetByCodeAsync(request.Code, cancellationToken);
            if (existingCurrency != null)
            {
                _logger.LogWarning("Currency already exists with code: {CurrencyCode}", request.Code);
                return Conflict($"Currency with code {request.Code} already exists");
            }

            // Create currency entity
            var currency = Domain.Entities.Currency.Create(
                request.Code,
                request.Symbol,
                request.Name,
                request.DecimalPlaces);

            // Save to repository
            await _currencyRepository.AddAsync(currency, cancellationToken);

            _logger.LogInformation("Currency created successfully with ID: {CurrencyId}", currency.Id);

            var currencyDto = CurrencyMapper.ToDto(currency);
            return CreatedAtAction(
                nameof(GetCurrency),
                new { id = currency.Id },
                currencyDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating currency with code: {CurrencyCode}", request.Code);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while creating the currency");
        }
    }

    /// <summary>
    /// Update an existing currency (Admin only)
    /// </summary>
    /// <param name="id">Currency ID</param>
    /// <param name="request">Currency update request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated currency</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CurrencyDto>> UpdateCurrency(
        Guid id,
        [FromBody] UpdateCurrencyRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Updating currency with ID: {CurrencyId}", id);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Get existing currency
            var currency = await _currencyRepository.GetByIdAsync(id, cancellationToken);
            if (currency == null)
            {
                _logger.LogWarning("Currency not found with ID: {CurrencyId}", id);
                return NotFound($"Currency with ID {id} not found");
            }

            // Update currency properties
            if (!string.IsNullOrEmpty(request.Symbol) && currency.Symbol != request.Symbol)
            {
                currency.UpdateSymbol(request.Symbol);
            }

            if (!string.IsNullOrEmpty(request.Name) && currency.Name != request.Name)
            {
                currency.UpdateName(request.Name);
            }

            if (request.DecimalPlaces.HasValue && currency.DecimalPlaces != request.DecimalPlaces.Value)
            {
                currency.UpdateDecimalPlaces(request.DecimalPlaces.Value);
            }

            // Save changes
            await _currencyRepository.UpdateAsync(currency, cancellationToken);

            _logger.LogInformation("Currency updated successfully with ID: {CurrencyId}", currency.Id);

            var currencyDto = CurrencyMapper.ToDto(currency);
            return Ok(currencyDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating currency with ID: {CurrencyId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the currency");
        }
    }

    /// <summary>
    /// Activate or deactivate a currency (Admin only)
    /// </summary>
    /// <param name="id">Currency ID</param>
    /// <param name="request">Status update request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated currency</returns>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CurrencyDto>> UpdateCurrencyStatus(
        Guid id,
        [FromBody] UpdateCurrencyStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Updating currency status for ID: {CurrencyId} to {IsActive}", id, request.IsActive);

            // Validate request
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Get existing currency
            var currency = await _currencyRepository.GetByIdAsync(id, cancellationToken);
            if (currency == null)
            {
                _logger.LogWarning("Currency not found with ID: {CurrencyId}", id);
                return NotFound($"Currency with ID {id} not found");
            }

            // Update status
            if (request.IsActive && !currency.IsActive)
            {
                currency.Activate();
            }
            else if (!request.IsActive && currency.IsActive)
            {
                currency.Deactivate();
            }

            // Save changes
            await _currencyRepository.UpdateAsync(currency, cancellationToken);

            _logger.LogInformation("Currency status updated successfully for ID: {CurrencyId}", currency.Id);

            var currencyDto = CurrencyMapper.ToDto(currency);
            return Ok(currencyDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating currency status for ID: {CurrencyId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while updating the currency status");
        }
    }

    /// <summary>
    /// Delete a currency (System Admin only)
    /// </summary>
    /// <param name="id">Currency ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SystemAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteCurrency(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Deleting currency with ID: {CurrencyId}", id);

            // Get existing currency
            var currency = await _currencyRepository.GetByIdAsync(id, cancellationToken);
            if (currency == null)
            {
                _logger.LogWarning("Currency not found with ID: {CurrencyId}", id);
                return NotFound($"Currency with ID {id} not found");
            }

            // Check if currency is in use (this would need to be implemented based on your business rules)
            // For now, we'll prevent deletion of active currencies
            if (currency.IsActive)
            {
                _logger.LogWarning("Cannot delete active currency with ID: {CurrencyId}", id);
                return Conflict("Cannot delete an active currency. Deactivate it first.");
            }

            // Delete currency
            await _currencyRepository.DeleteAsync(currency, cancellationToken);

            _logger.LogInformation("Currency deleted successfully with ID: {CurrencyId}", currency.Id);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting currency with ID: {CurrencyId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while deleting the currency");
        }
    }
}

// Request DTOs
public class CreateCurrencyRequest
{
    /// <summary>
    /// ISO 4217 currency code (e.g., USD, EUR, VND)
    /// </summary>
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Currency symbol (e.g., $, €, ₫)
    /// </summary>
    [Required]
    [StringLength(5)]
    public string Symbol { get; set; } = string.Empty;

    /// <summary>
    /// Currency display name (e.g., US Dollar, Euro, Vietnamese Dong)
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Number of decimal places for this currency (e.g., 2 for USD, 0 for VND)
    /// </summary>
    [Range(0, 4)]
    public int DecimalPlaces { get; set; } = 2;
}

public class UpdateCurrencyRequest
{
    /// <summary>
    /// Currency symbol (e.g., $, €, ₫)
    /// </summary>
    [StringLength(5)]
    public string? Symbol { get; set; }

    /// <summary>
    /// Currency display name (e.g., US Dollar, Euro, Vietnamese Dong)
    /// </summary>
    [StringLength(100)]
    public string? Name { get; set; }

    /// <summary>
    /// Number of decimal places for this currency (e.g., 2 for USD, 0 for VND)
    /// </summary>
    [Range(0, 4)]
    public int? DecimalPlaces { get; set; }
}

public class UpdateCurrencyStatusRequest
{
    /// <summary>
    /// Whether the currency should be active
    /// </summary>
    [Required]
    public bool IsActive { get; set; }
}