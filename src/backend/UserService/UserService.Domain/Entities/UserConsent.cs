// Ignore Spelling: Ip Timestamp

namespace UserService.Domain.Entities
{
    public class UserConsent
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string ConsentType { get; set; } = string.Empty; // e.g., "MarketingEmails", "TermsOfServiceV2.1"
        public bool IsGiven { get; set; }
        public DateTimeOffset Timestamp { get; set; } // When the consent status was last set (use DateTimeOffset for timezone awareness)
        public string? Version { get; set; } // For versioned consents like ToS or Privacy Policy
        public string? GrantedByIpAddress { get; set; } // Optional: IP address at time of consent

        public virtual ApplicationUser User { get; set; } = null!;

        public UserConsent()
        {
            Id = Guid.NewGuid();
            Timestamp = DateTimeOffset.UtcNow;
        }
    }
}