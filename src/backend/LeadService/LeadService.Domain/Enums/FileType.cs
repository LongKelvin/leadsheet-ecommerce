namespace LeadService.Domain.Enums;

/// <summary>
/// Defines the type of file associated with a leadsheet
/// </summary>
public enum FileType
{
    /// <summary>
    /// Main PDF sheet music file (required)
    /// </summary>
    MainPdf = 1,
    
    /// <summary>
    /// Auto-generated preview of the first pages (PDF)
    /// </summary>
    PdfPreview = 2,
    
    /// <summary>
    /// Audio preview file (MP3, WAV) - optional
    /// </summary>
    AudioPreview = 3,
    
    /// <summary>
    /// Thumbnail image for display
    /// </summary>
    Thumbnail = 4,
    
    /// <summary>
    /// Additional files (MIDI, MusicXML, etc.) - future extension
    /// </summary>
    Additional = 5
}