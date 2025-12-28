using Microsoft.Extensions.Logging;
using NotificationService.Application.Models.Email;
using NotificationService.Application.Services;
using RazorLight;
using System.Reflection;

namespace NotificationService.Infrastructure.Email;

/// <summary>
/// RazorLight-based email template renderer.
/// Renders .cshtml templates embedded as resources to HTML strings.
/// </summary>
public sealed class RazorEmailTemplateRenderer : IEmailTemplateRenderer
{
    private readonly RazorLightEngine _engine;
    private readonly ILogger<RazorEmailTemplateRenderer> _logger;

    public RazorEmailTemplateRenderer(ILogger<RazorEmailTemplateRenderer> logger)
    {
        _logger = logger;
        
        // Configure RazorLight to load templates from embedded resources
        _engine = new RazorLightEngineBuilder()
            .UseEmbeddedResourcesProject(typeof(RazorEmailTemplateRenderer).Assembly, "NotificationService.Infrastructure.Email.Templates")
            .UseMemoryCachingProvider()
            .Build();
    }

    public async Task<string> RenderAsync<TModel>(string templateName, TModel model) 
        where TModel : EmailTemplateModel
    {
        try
        {
            var templateKey = $"{templateName}.cshtml";
            
            _logger.LogDebug("Rendering email template: {TemplateKey}", templateKey);
            
            var result = await _engine.CompileRenderAsync(templateKey, model);
            
            _logger.LogDebug("Successfully rendered template: {TemplateKey}", templateKey);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to render email template: {TemplateName}", templateName);
            throw new InvalidOperationException($"Failed to render email template '{templateName}'", ex);
        }
    }
}
