using UserService.Domain.Enums;

namespace UserService.Domain.Entities
{
    public class RolePermission
    {
        public Guid RoleId { get; set; } // FK to ApplicationRole
        public Guid PermissionId { get; set; } // FK to Permission
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ApplicationRole Role { get; set; } = null!;

        public virtual Permission Permission { get; set; } = null!;
    }
}