namespace FileStorageService.Domain.Exceptions;

/// <summary>
/// Thrown when a file exceeds allowed size limits.
/// </summary>
public sealed class FileSizeExceededException(string? message = null) : Exception(message ?? "File size exceeds allowed limit.")
{
}
