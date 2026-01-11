namespace SheetImageProcessingService.Infrastructure.Configuration;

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
    /// Queue name for file uploaded events (consuming from FileStorageService).
    /// </summary>
    public string FileUploadedQueueName { get; init; } = "leadservice-file-uploaded";

    /// <summary>
    /// Queue name for sheet preview generated events (publishing to LeadService).
    /// </summary>
    public string SheetPreviewGeneratedQueueName { get; init; } = "leadservice-sheet-preview-generated";

    /// <summary>
    /// Maximum retry attempts for failed messages.
    /// </summary>
    public int MaxRetryAttempts { get; init; } = 3;

    /// <summary>
    /// Initial retry delay in milliseconds.
    /// </summary>
    public int InitialRetryDelayMs { get; init; } = 1000;
}
