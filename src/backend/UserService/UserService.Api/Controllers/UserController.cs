// Ignore Spelling: Api

using Microsoft.AspNetCore.Mvc;

namespace UserService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetUsers()
        {
            return Ok(new[] { "User A", "User B" });
        }
    }
}