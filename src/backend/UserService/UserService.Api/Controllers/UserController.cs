// Ignore Spelling: Api

using MediatR;

using Microsoft.AspNetCore.Mvc;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.Queries;

namespace UserService.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UserController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        [HttpGet("{id}")]
        public async Task<ActionResult<UserProfileDto>> GetUserProfile(string id)
        {
            // Convert from string to Guid
            if (!Guid.TryParse(id, out var userId))
            {
                return BadRequest("Invalid user ID format.");
            }

            var query = new GetUserByIdQuery(userId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<Result>> UpdateUserProfile([FromBody] UpdateUserProfileCommand request)
        {
            var result = await _mediator.Send(request);
            return result.Succeeded ? Ok(result) : BadRequest(result);
        }
    }
}