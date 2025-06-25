namespace UserService.Domain.Entities
{
    public class Permission
    {
        public Guid Id { get; set; } // Using Guid for PK
        public string Name { get; set; } = string.Empty; // e.g., "leadsheets.create", "orders.view.own"
        public string Description { get; set; } = string.Empty;
        public string Resource { get; set; } = string.Empty; // e.g., "Leadsheets", "Orders", "Users"
        public string Action { get; set; } = string.Empty; // e.g., "Create", "Read", "Update", "Delete", "Approve"
        public string? Category { get; set; } // e.g., "Content Management", "User Administration" for grouping in UI
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<RolePermission> RolePermissions { get; set; } = [];

        public virtual ICollection<UserPermissionAssignment> UserAssignments { get; set; } = [];

        public Permission()
        {
            Id = Guid.NewGuid();
        }
    }
}