namespace LeadService.Application.Constants;

/// <summary>
/// File constants for LeadService following UserService pattern
/// Defines service boundaries and file purposes for business logic validation
/// </summary>
public static class FileConstants
{
    public static class EntityTypes
    {
        public const string LeadSheet = "leadsheet";
    }

    public static class LeadSheetFilePurposes
    {
        public const string Main = "main";
        public const string AudioPreview = "audio";
        public const string Thumbnail = "thumbnail";
        public const string PdfPreview = "preview";
        
        public static readonly HashSet<string> AllLeadSheetPurposes = new(StringComparer.OrdinalIgnoreCase)
        {
            Main, AudioPreview, Thumbnail, PdfPreview
        };
    }

    public static class ServiceBoundaries
    {
        public static bool ShouldProcessInLeadService(string? entityType, string? purpose)
        {
            return !string.IsNullOrEmpty(entityType) && 
                   !string.IsNullOrEmpty(purpose) &&
                   string.Equals(entityType, EntityTypes.LeadSheet, StringComparison.OrdinalIgnoreCase) &&
                   LeadSheetFilePurposes.AllLeadSheetPurposes.Contains(purpose);
        }
    }
}