namespace Shared.Storage.Exceptions;

/// <summary>
/// Exception thrown when a requested object is not found in storage.
/// </summary>
public class ObjectNotFoundException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectNotFoundException"/> class.
    /// </summary>
    public ObjectNotFoundException() : base("The requested object was not found in storage.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectNotFoundException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The error message</param>
    public ObjectNotFoundException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectNotFoundException"/> class with a specified error message and inner exception.
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="innerException">The inner exception</param>
    public ObjectNotFoundException(string message, Exception innerException) : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectNotFoundException"/> class with bucket and key information.
    /// </summary>
    /// <param name="bucket">The bucket name</param>
    /// <param name="key">The object key</param>
    public ObjectNotFoundException(string bucket, string key)
        : base($"Object '{key}' not found in bucket '{bucket}'.")
    {
    }

    public ObjectNotFoundException(string bucket, string key, Exception innerException)
        : base($"Object '{key}' not found in bucket '{bucket}'.", innerException)
    {
    }
}
