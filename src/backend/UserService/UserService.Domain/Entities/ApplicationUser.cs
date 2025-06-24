using Microsoft.AspNetCore.Identity;

using UserService.Domain.Enums;

namespace UserService.Domain.Entities
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public string? DisplayName { get; set; }

        public string? FirstName { get; set; }
        public string? LastName { get; set; }

        public UserType UserType { get; set; } = UserType.Member;
        public UserStatus Status { get; set; } = UserStatus.PendingVerification;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }

        // Navigation Properties (Minimal)
        public virtual UserProfile? Profile { get; set; }

        // Navigation Properties
        public virtual ICollection<UserRole> UserRoles { get; set; } = [];

        public virtual ICollection<UserPermissionAssignment> DirectPermissions { get; set; } = [];
        public virtual ICollection<UserPreference> Preferences { get; set; } = [];
        public virtual ICollection<UserAddress> Addresses { get; set; } = [];
        public virtual ICollection<UserConsent> Consents { get; set; } = [];

        // For audit logs initiated by this user
        public virtual ICollection<AuditLogEntry> AuthoredAuditLogEntries { get; set; } = [];


        public ApplicationUser()
        {
            Activate();
        }

        // Business Methods
        public string GetFullName() => $"{FirstName} {LastName}".Trim();

        public void PromoteToComposer()
        {
            if (UserType != UserType.Member)
                throw new InvalidOperationException("Only members can become composers");
            UserType = UserType.Composer;
        }

        public void PromoteToSeller()
        {
            if (UserType != UserType.Member)
                throw new InvalidOperationException("Only members can become sellers");
            UserType = UserType.Seller;
        }

        public void Activate() => Status = UserStatus.Active;
        public void Deactivate() => Status = UserStatus.Inactive;

        public string? DeactivationReason { get; set; } = string.Empty;

        public bool IsActive() => Status == UserStatus.Active;



        public void UpdateLastLogin() => LastLoginAt = DateTime.UtcNow;

        public bool CanAccessPaidContent() =>
            UserType != UserType.Anonymous && Status == UserStatus.Active;
    }
}