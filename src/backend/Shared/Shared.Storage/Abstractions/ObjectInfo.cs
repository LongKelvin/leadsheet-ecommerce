namespace Shared.Storage.Abstractions;

/// <summary>
/// Represents metadata about a stored object.
/// </summary>
/// <param name="Etag">The ETag of the object (version identifier)</param>
/// <param name="Size">The size of the object in bytes</param>
/// <param name="LastModified">The last modification timestamp</param>
/// <param name="ContentType">The MIME type of the object</param>
public record ObjectInfo(
    string Etag,
    long Size,
    DateTimeOffset LastModified,
    string ContentType);
