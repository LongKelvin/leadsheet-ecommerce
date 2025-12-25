using FileStorageService.Application.DTOs;
using MediatR;

namespace FileStorageService.Application.Features.Files.GenerateUploadUrl;

/// <summary>
/// Command to generate pre-signed upload URLs for direct client uploads.
/// Critical for Draft workflow in LeadService integration.
/// </summary>
public class GenerateUploadUrlCommand : IRequest<GenerateUploadUrlResponseDto>
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public Guid UserId { get; set; }
    public long? FileSize { get; set; }
    public string? Metadata { get; set; }
    public string AuthToken { get; set; } = string.Empty;
    public List<string>? UserRoles { get; set; } = new();
    public string? ReplaceFileId { get; set; } // ID of file to replace
}