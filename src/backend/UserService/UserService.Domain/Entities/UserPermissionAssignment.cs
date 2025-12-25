namespace UserService.Domain.Entities
{
    public class UserPermissionAssignment
    {
        public Guid UserId { get; set; } // FK to ApplicationUser
        public Guid PermissionId { get; set; } // FK to Permission
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
        public Guid? AssignedByUserId { get; set; } // FK to ApplicationUser (who assigned the permission)

        // Navigation properties
        public virtual ApplicationUser User { get; set; } = null!;

        public virtual Permission Permission { get; set; } = null!;
        public virtual ApplicationUser? AssignedByUser { get; set; }
    }
}