namespace FileStorageService.Infrastructure.Configuration;

/// <summary>
/// Azure Service Bus configuration options.
/// </summary>
public sealed class ServiceBusOptions
{
    public const string SectionName = "ServiceBus";

    /// <summary>
    /// Azure Service Bus connection string.
    /// </summary>
    public string ConnectionString { get; init; } = string.Empty;

    /// <summary>
    /// Queue name for file uploaded events.
    /// </summary>
    public string FileUploadedQueueName { get; init; } = "file-uploaded";

    /// <summary>
    /// Queue name for file deleted events.
    /// </summary>
    public string FileDeletedQueueName { get; init; } = "file-deleted";

    /// <summary>
    /// Queue name for file replaced events.
    /// </summary>
    public string FileReplacedQueueName { get; init; } = "file-replaced";

    /// <summary>
    /// Indicates whether Service Bus is configured (has a valid connection string).
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
