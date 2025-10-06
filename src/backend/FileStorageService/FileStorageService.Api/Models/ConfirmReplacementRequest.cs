using System.ComponentModel.DataAnnotations;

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
    public string NewFileId { get; set; } = string.Empty;

    /// <summary>
    /// Optional metadata about the replacement
    /// </summary>
    public Dictionary<string, string>? Metadata { get; set; }
}