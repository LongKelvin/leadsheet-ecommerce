namespace FileStorageService.Domain.Exceptions;

public sealed class AccessDeniedException(string? message = null) : Exception(message ?? "Access denied.")
{
}
