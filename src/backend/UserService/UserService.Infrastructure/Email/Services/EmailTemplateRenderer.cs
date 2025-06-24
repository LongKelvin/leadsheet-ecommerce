using Microsoft.Extensions.Logging;

using RazorLight;

using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Email.Services
{
    public class EmailTemplateRenderer(ILogger<EmailTemplateRenderer> logger) : IEmailTemplateRenderer
    {
        private readonly RazorLightEngine _razorEngine = new RazorLightEngineBuilder()
            .UseFileSystemProject(GetEmailTemplatesPath())
            .UseMemoryCachingProvider()
            .Build();

        public static string GetEmailTemplatesPath()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(baseDirectory, "Email", "EmailTemplates");
        }

        public async Task<string?> RenderAsync<TModel>(string templateName, TModel model)
        {
            try
            {
                return await _razorEngine.CompileRenderAsync(templateName, model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, ex.Message);

                return null;
            }
        }
    }
}