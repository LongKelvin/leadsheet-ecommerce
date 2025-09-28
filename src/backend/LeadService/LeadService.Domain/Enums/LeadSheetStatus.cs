namespace LeadService.Domain.Enums;

/// <summary>
/// LeadSheet status for Draft workflow - separate from Visibility
/// Follows UserService pattern for temporary file handling and confirmation workflow
/// </summary>
public enum LeadSheetStatus
{
    /// <summary>
    /// Initial state - no files uploaded yet
    /// </summary>
    Draft = 0,
    
    /// <summary>
    /// Files uploaded and confirmed - ready for publishing
    /// Equivalent to UserService confirmed avatar state
    /// </summary>
    Ready = 1,
    
    /// <summary>
    /// Published and available for purchase
    /// </summary>
    Published = 2,
    
    /// <summary>
    /// Archived - no longer available
    /// </summary>
    Archived = 3
}