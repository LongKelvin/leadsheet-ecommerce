using Microsoft.AspNetCore.Identity;

namespace UserService.Domain.Entities
{
    public class Role : IdentityRole<Guid>
    {
        public string? Description { get; set; }
    }
}
