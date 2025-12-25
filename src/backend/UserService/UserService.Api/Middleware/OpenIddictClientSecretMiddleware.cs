// Ignore Spelling: Middleware Dict Iddict

using System.Text;

namespace UserService.Api.Middleware
{
    public class OpenIddictClientSecretMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<OpenIddictClientSecretMiddleware> logger)
    {
        private readonly RequestDelegate _next = next;
        private readonly IConfiguration _configuration = configuration;
        private readonly ILogger<OpenIddictClientSecretMiddleware> _logger = logger;

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.StartsWithSegments("/connect/token") && context.Request.Method == "POST")
            {
                // Check if the request is external (e.g., from frontend)
                bool isExternalRequest = context.Request.Headers.ContainsKey("Origin") ||
                                        context.Request.Headers.ContainsKey("Referer");

                if (!isExternalRequest)
                {
                    // Skip middleware for internal requests (e.g., from ConnectController)
                    await _next(context);
                    return;
                }

                try
                {
                    // Enable buffering to read request body
                    context.Request.EnableBuffering();

                    // Read request body
                    var reader = new StreamReader(
                        context.Request.Body,
                        Encoding.UTF8,
                        false,
                        leaveOpen: true);
                    var body = await reader.ReadToEndAsync();
                    context.Request.Body.Position = 0; // Reset body position

                    // Parse form-urlencoded body
                    var formData = System.Web.HttpUtility.ParseQueryString(body);
                    var grantType = formData["grant_type"];
                    var clientId = formData["client_id"];

                    if (string.IsNullOrEmpty(grantType) || string.IsNullOrEmpty(clientId))
                    {
                        _logger.LogWarning("Missing grant_type or client_id in /connect/token request.");
                        context.Response.StatusCode = 400;
                        await context.Response.WriteAsync(
                            "{\"error\":\"invalid_request\",\"error_description\":\"Missing grant_type or client_id.\"}");
                        return;
                    }

                    // Inject client_secret for authorization_code or password grant types
                    if (grantType == "authorization_code" || grantType == "password")
                    {
                        var clientSecret = _configuration["OpenIddict:ClientSecret"];
                        if (string.IsNullOrEmpty(clientSecret))
                        {
                            _logger.LogError("Client secret not configured.");
                            context.Response.StatusCode = 500;
                            await context.Response.WriteAsync(
                                "{\"error\":\"server_error\",\"error_description\":\"Authentication configuration error.\"}");
                            return;
                        }

                        // Add client_secret to form data
                        formData["client_secret"] = clientSecret;

                        // Rewrite request body
                        var newBody = formData.ToString();
                        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(newBody!));
                        context.Request.ContentLength = newBody!.Length;
                    }

                    // Continue to ConnectController
                    await _next(context);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in OpenIddictClientSecretMiddleware.");
                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsync(
                        "{\"error\":\"server_error\",\"error_description\":\"An error occurred during request processing.\"}");
                }
            }
            else
            {
                // Pass through other requests
                await _next(context);
            }
        }
    }

    public static class ClientSecretMiddlewareExtensions
    {
        public static IApplicationBuilder UseClientSecretMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<OpenIddictClientSecretMiddleware>();
        }
    }
}
