namespace LeadService.Domain.Enums;

/// <summary>
/// Defines the visibility and access level of a leadsheet
/// </summary>
public enum Visibility
{
    /// <summary>
    /// Only the creator can view and edit. Not discoverable by others.
    /// </summary>
    Draft = 1,
    
    /// <summary>
    /// Creator and specifically invited users can view. Not publicly discoverable.
    /// </summary>
    Private = 2,
    
    /// <summary>
    /// Everyone can discover and view (based on pricing). Publicly listed.
    /// </summary>
    Public = 3
}