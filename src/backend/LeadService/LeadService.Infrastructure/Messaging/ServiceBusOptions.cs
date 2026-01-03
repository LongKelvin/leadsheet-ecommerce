using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Configuration options for Azure Service Bus messaging.
/// When ConnectionString is configured, the service will use Azure Service Bus instead of RabbitMQ.
/// </summary>
public class ServiceBusOptions
{
    public const string SectionName = "ServiceBus";

    /// <summary>
    /// Azure Service Bus connection string. If empty, RabbitMQ will be used instead.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Queue name for file uploaded events from FileStorageService.
    /// </summary>
    public string FileUploadedQueueName { get; set; } = "leadservice-file-uploaded";

    /// <summary>
    /// Queue name for file replaced events from FileStorageService.
    /// </summary>
    public string FileReplacedQueueName { get; set; } = "leadservice-file-replaced";

    /// <summary>
    /// Queue name for sheet preview generated events from SheetImageProcessingService.
    /// </summary>
    public string SheetPreviewGeneratedQueueName { get; set; } = "leadservice-sheet-preview-generated";

    /// <summary>
    /// Returns true if Azure Service Bus is configured (ConnectionString is not empty).
    /// </summary>
    public bool IsConfigured => !string.IsNullOrEmpty(ConnectionString);
}
