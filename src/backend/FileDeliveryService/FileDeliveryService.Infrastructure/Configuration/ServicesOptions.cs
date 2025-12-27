using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// External service URL options.
/// Binds to "Services" section in configuration.
/// </summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    /// <summary>
    /// LeadService configuration.
    /// </summary>
    [Required]
    public LeadServiceOptions LeadService { get; set; } = new();
}

/// <summary>
/// LeadService URL configuration.
/// </summary>
public sealed class LeadServiceOptions
{
    /// <summary>
    /// Base URL for LeadService API.
    /// </summary>
    [Required(ErrorMessage = "LeadService BaseUrl is required")]
    [Url(ErrorMessage = "LeadService BaseUrl must be a valid URL")]
    public string BaseUrl { get; set; } = string.Empty;
}
