using System.ComponentModel.DataAnnotations;

namespace OrderService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for external service URLs.
/// </summary>
public class ServicesOptions
{
    public const string SectionName = "Services";

    /// <summary>
    /// LeadService configuration.
    /// </summary>
    [Required]
    public ServiceEndpoint LeadService { get; init; } = new();

    /// <summary>
    /// UserService configuration.
    /// </summary>
    [Required]
    public ServiceEndpoint UserService { get; init; } = new();

    /// <summary>
    /// PaymentService configuration.
    /// </summary>
    [Required]
    public ServiceEndpoint PaymentService { get; init; } = new();
}

/// <summary>
/// Configuration for a single service endpoint.
/// </summary>
public class ServiceEndpoint
{
    /// <summary>
    /// Base URL for the service.
    /// </summary>
    [Required(ErrorMessage = "Service BaseUrl is required")]
    [Url(ErrorMessage = "Service BaseUrl must be a valid URL")]
    public string BaseUrl { get; init; } = default!;
}
