using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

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
    /// Queue name for email confirmation events.
    /// </summary>
    public string EmailConfirmationQueueName { get; init; } = "email-confirmation";

    /// <summary>
    /// Queue name for user registered events.
    /// </summary>
    public string UserRegisteredQueueName { get; init; } = "user-registered";
}
