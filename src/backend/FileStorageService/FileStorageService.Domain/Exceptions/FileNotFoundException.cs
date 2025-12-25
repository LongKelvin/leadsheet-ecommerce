namespace FileStorageService.Domain.Exceptions;

/// <summary>
/// Thrown when a requested file does not exist.
/// </summary>
public sealed class FileNotFoundException(string? message = null) : Exception(message ?? "File not found.")
{
}
