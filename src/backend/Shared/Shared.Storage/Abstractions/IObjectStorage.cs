namespace Shared.Storage.Abstractions;

/// <summary>
/// Defines a unified interface for object storage operations across multiple cloud providers.
/// Supports MinIO, Azure Blob Storage, AWS S3, and other S3-compatible services.
/// </summary>
public interface IObjectStorage
{
    /// <summary>
    /// Generates a presigned URL for uploading an object directly from the client.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="expires">The duration for which the URL is valid</param>
    /// <param name="metadata">Optional metadata to associate with the object</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>A presigned URL that clients can use to upload the object</returns>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    /// <exception cref="ArgumentException">Thrown when expires is zero or negative</exception>
    Task<string> GetPresignedPutUrlAsync(
        string bucket, 
        string key, 
        TimeSpan expires, 
        IDictionary<string, string>? metadata = null, 
        CancellationToken ct = default);

    /// <summary>
    /// Generates a presigned URL for downloading an object directly from storage.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="expires">The duration for which the URL is valid</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>A presigned URL that clients can use to download the object</returns>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    /// <exception cref="ArgumentException">Thrown when expires is zero or negative</exception>
    Task<string> GetPresignedGetUrlAsync(
        string bucket, 
        string key, 
        TimeSpan expires, 
        CancellationToken ct = default);

    /// <summary>
    /// Downloads an object from storage as a stream.
    /// The caller is responsible for disposing the returned stream.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>A stream containing the object data</returns>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    /// <exception cref="ObjectNotFoundException">Thrown when the object does not exist</exception>
    Task<Stream> DownloadObjectAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    /// <summary>
    /// Uploads an object to storage from a stream.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="data">The stream containing the data to upload</param>
    /// <param name="contentType">The MIME type of the object</param>
    /// <param name="metadata">Optional metadata to associate with the object</param>
    /// <param name="ct">Cancellation token</param>
    /// <exception cref="ArgumentNullException">Thrown when required parameters are null or empty</exception>
    Task UploadStreamAsync(
        string bucket, 
        string key, 
        Stream data, 
        string contentType, 
        IDictionary<string, string>? metadata = null, 
        CancellationToken ct = default);

    /// <summary>
    /// Retrieves metadata information about a stored object.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Metadata information about the object</returns>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    /// <exception cref="ObjectNotFoundException">Thrown when the object does not exist</exception>
    Task<ObjectInfo> GetObjectInfoAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    /// <summary>
    /// Deletes an object from storage.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="ct">Cancellation token</param>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    Task DeleteObjectAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    /// <summary>
    /// Checks if an object exists in storage.
    /// </summary>
    /// <param name="bucket">The name of the bucket</param>
    /// <param name="key">The object key (path) within the bucket</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>True if the object exists, false otherwise</returns>
    /// <exception cref="ArgumentNullException">Thrown when bucket or key is null or empty</exception>
    Task<bool> ObjectExistsAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);
}
