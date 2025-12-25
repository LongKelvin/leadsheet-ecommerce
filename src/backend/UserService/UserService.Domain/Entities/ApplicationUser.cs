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

        // Guest user fields for anonymous purchases
        public bool IsGuestAccount { get; set; }
        public DateTime? GuestCreatedAt { get; set; }
        public DateTime? GuestConvertedAt { get; set; }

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

        public bool IsActive => Status == UserStatus.Active;

        public void UpdateLastLogin() => LastLoginAt = DateTime.UtcNow;

        public bool CanAccessPaidContent() =>
            UserType != UserType.Anonymous && Status == UserStatus.Active;

        /// <summary>
        /// Creates a guest user for anonymous purchases.
        /// Guest users can complete purchases but cannot login until converted.
        /// </summary>
        public static ApplicationUser CreateGuest(string email, string? fullName)
        {
            var nameParts = SplitFullName(fullName);
            
            return new ApplicationUser
            {
                Id = Guid.NewGuid(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                UserName = email, // Use email as username for guest
                NormalizedUserName = email.ToUpperInvariant(),
                FirstName = nameParts.firstName,
                LastName = nameParts.lastName,
                DisplayName = fullName ?? "Guest User",
                EmailConfirmed = false, // Require email verification before file download
                IsGuestAccount = true,
                GuestCreatedAt = DateTime.UtcNow,
                UserType = UserType.Member,
                Status = UserStatus.PendingVerification,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
                // No PasswordHash - cannot login until converted
            };
        }

        /// <summary>
        /// Converts guest account to full account with password.
        /// </summary>
        public void ConvertToFullAccount(string passwordHash)
        {
            if (!IsGuestAccount)
                throw new InvalidOperationException("Only guest accounts can be converted");
            
            if (string.IsNullOrWhiteSpace(passwordHash))
                throw new ArgumentException("Password hash is required", nameof(passwordHash));
            
            IsGuestAccount = false;
            GuestConvertedAt = DateTime.UtcNow;
            PasswordHash = passwordHash;
            Status = UserStatus.Active; // Activate account after conversion
        }

        private static (string firstName, string lastName) SplitFullName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return ("Guest", "User");

            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => ("Guest", "User"),
                1 => (parts[0], ""),
                _ => (parts[0], string.Join(" ", parts.Skip(1)))
            };
        }
    }
}