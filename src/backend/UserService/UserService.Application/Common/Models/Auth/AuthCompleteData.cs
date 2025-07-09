// Ignore Spelling: Auth

namespace UserService.Application.Common.Models.Auth
{
    public class CompletionData
    {
        public string? UserId { get; set; }
        public ClaimData[] Claims { get; set; } = [];
    }

    public class ClaimData
    {
        public string Type { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
