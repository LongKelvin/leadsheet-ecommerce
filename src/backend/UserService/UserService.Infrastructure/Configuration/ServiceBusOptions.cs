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
    [Required]
    public string ConnectionString { get; init; } = default!;

    /// <summary>
    /// Queue name for file uploaded events.
    /// </summary>
    public string FileUploadedQueueName { get; init; } = "file-uploaded";

    /// <summary>
    /// Queue name for email confirmation events.
    /// </summary>
    public string EmailConfirmationQueueName { get; init; } = "email-confirmation";
}
