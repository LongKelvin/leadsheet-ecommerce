// Ignore Spelling: Api

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserService.Application.Auth.Commands;

using UserService.Application.Auth.Queries;

using UserService.Contracts.Auth;

namespace UserService.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    //[Authorize(Policy = "SelfOrAdmin")]
    public class UserController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        [HttpGet("{id}")]
        public async Task<ActionResult<UserProfileResponse>> GetUserProfile(string id)
        {
            var query = new GetUserByIdQuery(id);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<AuthResponse>> UpdateUserProfile(string id, [FromBody] UpdateUserProfileRequest request)
        {
            var command = new UpdateUserProfileCommand(id, request.Email, request.Username, request.DisplayName, request.PhoneNumber);
            var result = await _mediator.Send(command);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }
}