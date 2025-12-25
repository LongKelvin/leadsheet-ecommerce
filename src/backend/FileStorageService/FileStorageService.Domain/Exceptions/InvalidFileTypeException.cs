namespace FileStorageService.Domain.Exceptions;

/// <summary>
/// Thrown for unsupported file formats.
/// </summary>
public sealed class InvalidFileTypeException(string? message = null) : Exception(message ?? "Invalid or unsupported file type.")
{
}
