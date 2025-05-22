using Microsoft.AspNetCore.Identity;

namespace UserService.Domain.Entities
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string? DisplayName { get; set; }
    }
}
