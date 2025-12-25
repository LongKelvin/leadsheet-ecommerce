namespace UserService.Application.Constants;

/// <summary>
/// Constants for file-related operations and business logic.
/// Defines what file types and purposes UserService should handle.
/// </summary>
public static class FileConstants
{
    /// <summary>
    /// Entity types that UserService is responsible for.
    /// </summary>
    public static class EntityTypes
    {
        public const string User = "user";
    }

    /// <summary>
    /// File purposes that UserService should process for user-related files.
    /// Following the coding instructions for service boundaries.
    /// </summary>
    public static class UserFilePurposes
    {
        public const string Avatar = "avatar";
        public const string Audio = "audio";
        public const string Temp = "temp";

        /// <summary>
        /// All user file purposes that UserService should handle.
        /// </summary>
        public static readonly HashSet<string> AllUserPurposes = new(StringComparer.OrdinalIgnoreCase)
        {
            Avatar,
            Audio,
            Temp
        };
    }

    /// <summary>
    /// File purposes for other services as defined in coding instructions.
    /// Helps maintain awareness of cross-service file operations.
    /// </summary>
    public static class LeadServiceFilePurposes
    {
        public const string Main = "main";
        public const string Watermarked = "watermarked";
        public const string AudioPreview = "audio";
        public const string Processing = "processing";
    }

    public static class PaymentServiceFilePurposes
    {
        public const string ProductImage = "image";
        public const string ProductDescription = "description";
    }

    public static class OrderServiceFilePurposes
    {
        public const string DeliveryFile = "delivery";
    }

    /// <summary>
    /// File purposes by service boundary as defined in coding instructions.
    /// </summary>
    public static class ServiceBoundaries
    {
        /// <summary>
        /// UserService boundary - User-owned files
        /// </summary>
        public static readonly Dictionary<string, HashSet<string>> UserServiceFiles = new(StringComparer.OrdinalIgnoreCase)
        {
            [EntityTypes.User] = UserFilePurposes.AllUserPurposes
        };

        /// <summary>
        /// Check if a file event should be processed by UserService.
        /// </summary>
        public static bool ShouldProcessInUserService(string? entityType, string? purpose)
        {
            if (string.IsNullOrEmpty(entityType) || string.IsNullOrEmpty(purpose))
                return false;

            return UserServiceFiles.TryGetValue(entityType, out var purposes) && 
                   purposes.Contains(purpose);
        }
    }
}
