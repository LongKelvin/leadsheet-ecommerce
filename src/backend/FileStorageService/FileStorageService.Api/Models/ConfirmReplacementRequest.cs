using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models;

/// <summary>
/// Request model for confirming file replacement after upload completion
/// </summary>
public class ConfirmReplacementRequest
{
    /// <summary>
    /// The ID of the new file that was uploaded
    /// </summary>
    [Required]
    [JsonPropertyName("newFileId")]
    public string NewFileId { get; set; } = string.Empty;

    /// <summary>
    /// The ID of the leadsheet this file belongs to (optional, for validation)
    /// </summary>
    [JsonPropertyName("leadsheetId")]
    public Guid? LeadsheetId { get; set; }

    /// <summary>
    /// When the user confirmed the replacement (client timestamp)
    /// </summary>
    [JsonPropertyName("confirmedAt")]
    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Optional reason for the replacement
    /// </summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    /// <summary>
    /// Additional metadata about the replacement (deprecated - use specific properties above)
    /// </summary>
    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }
}