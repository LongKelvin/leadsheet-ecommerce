// Ignore Spelling: Bio

// Ignore Spelling: Bio

namespace UserService.Domain.Entities
{
    public class UserProfile
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }

        // Profile Info
        public string? Bio { get; set; }

        public string? ProfilePictureUrl { get; set; }
        public string? CompanyName { get; set; }
        public DateTime? DateOfBirth { get; set; }

        // Music Specific
        public string? MusicalGenres { get; set; } // JSON string or comma-separated

        public string? Instruments { get; set; }   // JSON string or comma-separated
        public string? Website { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ApplicationUser User { get; set; } = null!;
    }
}