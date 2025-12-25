// Ignore Spelling: Ip Timestamp

// Ignore Spelling: Ip

namespace UserService.Domain.Entities
{
    public class AuditLogEntry
    {
        public Guid Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public Guid? UserId { get; set; } // User who performed the action
        public string ActionType { get; set; } = string.Empty; // e.g., "UserLogin", "PasswordReset", "RoleAssignedToUser"
        public string? EntityType { get; set; } // e.g., "ApplicationUser", "ApplicationRole"
        public string? EntityId { get; set; } // String to accommodate Guid or int PKs of other entities
        public string? Changes { get; set; } // JSON string representing old/new values or details
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public bool Success { get; set; } = true; // Was the audited action successful?
        public string? FailureReason { get; set; } // If not successful

        // Navigation property to the user who performed the action
        public virtual ApplicationUser? User { get; set; }

        public AuditLogEntry()
        {
            Id = Guid.NewGuid();
        }
    }
}