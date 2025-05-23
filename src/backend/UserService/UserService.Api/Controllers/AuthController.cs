// Ignore Spelling: Auth

using Microsoft.AspNetCore.Mvc;

using UserService.Application.Dtos;
using UserService.Application.Services.Interfaces;

namespace UserService.Api.Controllers;

[Route("auth")]
[ApiController]
public class AuthController(IUserService userService, ILogger<AuthController> logger) : ControllerBase
{
    private readonly IUserService _userService = userService;
    private readonly ILogger<AuthController> _logger = logger;

    /// <summary>
    /// Registers a new user with the Member role.
    /// </summary>
    /// <param name="request">Registration details.</param>
    /// <returns>User details.</returns>
    /// <response code="201">User created successfully.</response>
    /// <response code="400">Invalid request data.</response>
    /// <response code="409">Email already exists.</response>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
    {
        _logger.LogInformation("Registration attempt for email: {Email}", request.Email);

        try
        {
            var user = await _userService.RegisterAsync(request);

            _logger.LogInformation("User registered successfully. ID: {UserId}, Email: {Email}", user.Id, user.Email);
            return CreatedAtAction(nameof(Register), new { id = user.Id }, user);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("UserName") || ex.Message.Contains("Email"))
        {
            _logger.LogWarning("Registration failed: duplicate email {Email}", request.Email);
            return Conflict(new { Error = "Email already exists." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Registration failed due to invalid operation. Email: {Email}", request.Email);
            return BadRequest(new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Unexpected error during registration. Email: {Email}", request.Email);
            return StatusCode(StatusCodes.Status500InternalServerError, new { Error = "An unexpected error occurred." });
        }
    }
}
