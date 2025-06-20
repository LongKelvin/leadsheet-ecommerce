using Microsoft.AspNetCore.Identity;

using UserService.Domain.Entities;

namespace UserService.Domain.Enums
{
    public class ApplicationRole : IdentityRole<Guid>
    {
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public bool IsSystemRole { get; set; } = false; // Prevents deletion of core roles like "Admin"

        // Navigation properties
        public virtual ICollection<UserRole> UserRoles { get; set; } = [];

        public virtual ICollection<RolePermission> RolePermissions { get; set; } = [];

        public ApplicationRole() : base()
        {
        }

        public ApplicationRole(string roleName) : base(roleName)
        {
        }
    }
}