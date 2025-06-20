using UserService.Domain.Enums;

namespace UserService.Domain.Entities
{
    public class UserAddress
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } // FK to ApplicationUser
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string StateOrProvince { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty; // ISO 3166-1 alpha-2
        public string Country { get; set; } = string.Empty;
        public AddressType AddressType { get; set; } = AddressType.Billing;
        public bool IsPrimary { get; set; } = false;
        public string? ContactName { get; set; } // If different from user's name
        public string? ContactPhoneNumber { get; set; } // Specific to this address

        public string? AdditionalInfo { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

        public virtual ApplicationUser User { get; set; } = null!;

        public UserAddress()
        {
            Id = Guid.NewGuid();
        }
    }
}