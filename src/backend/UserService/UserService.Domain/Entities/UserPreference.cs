namespace UserService.Domain.Entities
{
    public class UserPreference
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } // FK to ApplicationUser
        public string Key { get; set; } = string.Empty; // e.g., "Notification.Email.NewLeadsheet", "UI.Theme"
        public string Value { get; set; } = string.Empty; // Can be simple string, or JSON for complex objects
        public DateTime CreatedAt { get; set; }
        public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

        public virtual ApplicationUser User { get; set; } = null!;

        public UserPreference()
        {
            Id = Guid.NewGuid();
        }
    }
}