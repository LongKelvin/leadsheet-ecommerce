// Ignore Spelling: Auth

using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace UserService.Infrastructure.ExternalAuth
{
    public static class ExternalAuthenticationExtensions
    {
        public const string ExternalCookieScheme = "ExternalCookie";

        public static AuthenticationBuilder AddExternalAuthentication(this AuthenticationBuilder builder, IConfiguration configuration)
        {
            builder.AddCookie(ExternalCookieScheme, options =>
            {
                options.Cookie.Name = "UserService.ExternalAuth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.None;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

                // For SPAs, we don't want to redirect on 401. We want to return the status code.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });

            AddGoogleAuth(builder, configuration);

            return builder;
        }

        private static void AddGoogleAuth(AuthenticationBuilder builder, IConfiguration configuration)
        {
            var googleSection = configuration.GetSection("Authentication:Google");

            // Read values directly from configuration (populated by environment variables or user-secrets)
            var clientId = googleSection["ClientId"];
            var clientSecret = googleSection["ClientSecret"];
            var userInformationEndpoint = googleSection["UserInformationEndpoint"] ?? "https://www.googleapis.com/oauth2/v3/userinfo";
            
            // Explicit redirect URI for APIM gateway (bypasses ForwardedHeaders issues)
            var explicitRedirectUri = googleSection["RedirectUri"];

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new InvalidOperationException(
                    "Google OAuth configuration missing. Ensure Authentication:Google:ClientId and Authentication:Google:ClientSecret are configured.");
            }

            builder.AddGoogle(options =>
            {
                options.SignInScheme = IdentityConstants.ExternalScheme;

                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                options.CallbackPath = "/signin-google";

                options.UserInformationEndpoint = userInformationEndpoint;
                options.SaveTokens = true;
                options.Scope.Add("profile");
                options.Scope.Add("email");

                // Map the Google-specific claims to the standard claim types
                options.ClaimActions.MapJsonKey(ClaimTypes.GivenName, "given_name");
                options.ClaimActions.MapJsonKey(ClaimTypes.Surname, "family_name");
                options.ClaimActions.MapJsonKey("urn:google:picture", "picture", "url");

                options.CorrelationCookie.SameSite = SameSiteMode.None;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
                options.CorrelationCookie.HttpOnly = true;

                // CRITICAL: Explicitly override redirect_uri for APIM gateway
                // This bypasses unreliable ForwardedHeaders for OAuth flows
                if (!string.IsNullOrWhiteSpace(explicitRedirectUri))
                {
                    // Use a custom backchannel handler to intercept and modify token requests
                    options.BackchannelHttpHandler = new RedirectUriFixingHandler(explicitRedirectUri);
                    
                    options.Events = new OAuthEvents
                    {
                        OnRedirectToAuthorizationEndpoint = context =>
                        {
                            // Replace the auto-generated redirect_uri with our explicit one
                            var uri = new Uri(context.RedirectUri);
                            var query = QueryHelpers.ParseQuery(uri.Query);
                            
                            // Update the redirect_uri parameter
                            query["redirect_uri"] = explicitRedirectUri;
                            
                            var newQuery = QueryString.Create(query);
                            var newUri = $"{uri.GetLeftPart(UriPartial.Path)}{newQuery}";
                            
                            context.Response.Redirect(newUri);
                            return Task.CompletedTask;
                        },
                        OnRemoteFailure = context =>
                        {
                            var logger = context.HttpContext.RequestServices
                                .GetService<ILoggerFactory>()
                                ?.CreateLogger("GoogleOAuth");
                            logger?.LogError(context.Failure, "Google OAuth remote failure");
                            
                            return Task.CompletedTask;
                        }
                    };
                }
            });
        }
    }
    
    /// <summary>
    /// Custom HTTP handler that intercepts OAuth token requests and fixes the redirect_uri parameter.
    /// This is necessary when running behind a reverse proxy (APIM) that doesn't properly forward headers.
    /// </summary>
    internal class RedirectUriFixingHandler : DelegatingHandler
    {
        private readonly string _explicitRedirectUri;
        
        public RedirectUriFixingHandler(string explicitRedirectUri)
        {
            _explicitRedirectUri = explicitRedirectUri;
            InnerHandler = new HttpClientHandler();
        }
        
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Only modify POST requests to the token endpoint
            if (request.Method == HttpMethod.Post && request.Content != null)
            {
                var content = await request.Content.ReadAsStringAsync(cancellationToken);
                
                // Parse the form data and replace redirect_uri if present
                if (content.Contains("redirect_uri="))
                {
                    var formData = QueryHelpers.ParseQuery(content);
                    
                    if (formData.ContainsKey("redirect_uri"))
                    {
                        formData["redirect_uri"] = _explicitRedirectUri;
                        
                        // Rebuild the form content
                        var newContent = new FormUrlEncodedContent(
                            formData.SelectMany(kvp => kvp.Value.Select(v => new KeyValuePair<string, string>(kvp.Key, v ?? string.Empty)))
                        );
                        
                        request.Content = newContent;
                    }
                }
            }
            
            return await base.SendAsync(request, cancellationToken);
        }
    }
}