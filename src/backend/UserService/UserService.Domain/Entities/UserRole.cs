using Microsoft.AspNetCore.Identity;

using UserService.Domain.Enums;

namespace UserService.Domain.Entities
{
    public class UserRole : IdentityUserRole<Guid>
    {
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
        public Guid? AssignedByUserId { get; set; } // FK to ApplicationUser (who assigned the role)

        // Navigation properties
        public virtual ApplicationUser User { get; set; } = null!;

        public virtual ApplicationRole Role { get; set; } = null!;
        public virtual ApplicationUser? AssignedByUser { get; set; }
    }
}