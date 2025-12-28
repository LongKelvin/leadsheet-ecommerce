using NotificationService.Application.Models.Email;

namespace NotificationService.Application.Services;

/// <summary>
/// Abstraction for rendering email templates to HTML.
/// Decouples template rendering from email sending.
/// </summary>
public interface IEmailTemplateRenderer
{
    /// <summary>
    /// Renders an email template with the provided model.
    /// </summary>
    /// <typeparam name="TModel">Type of the email template model</typeparam>
    /// <param name="templateName">Name of the template (e.g., "DigitalDelivery")</param>
    /// <param name="model">Strongly-typed model with template data</param>
    /// <returns>Rendered HTML content</returns>
    Task<string> RenderAsync<TModel>(string templateName, TModel model) 
        where TModel : EmailTemplateModel;
}
