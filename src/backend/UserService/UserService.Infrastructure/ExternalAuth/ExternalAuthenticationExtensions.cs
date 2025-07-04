// Ignore Spelling: Auth

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
            var googleSection = configuration.GetSection("Authentication:Google") ?? throw new InvalidOperationException("Google authentication configuration section missing");

            // Read env var keys from config
            var clientIdEnvKey = googleSection["ClientId"] ?? throw new InvalidOperationException("Google ClientId config missing");
            var clientSecretEnvKey = googleSection["ClientSecret"] ?? throw new InvalidOperationException("Google ClientSecret config missing");

            // Read actual secret values from environment variables
            var clientId = Environment.GetEnvironmentVariable(clientIdEnvKey);
            var clientSecret = Environment.GetEnvironmentVariable(clientSecretEnvKey);

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new InvalidOperationException($"Google OAuth secrets not found in environment variables '{clientIdEnvKey}', '{clientSecretEnvKey}'");
            }

            builder.AddGoogle(options =>
            {
                //options.SignInScheme = ExternalCookieScheme;
                options.SignInScheme = IdentityConstants.ExternalScheme;

                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                //options.CallbackPath = googleSection["CallbackPath"] ?? "/connect/google/callback";
                //options.CallbackPath = "/connect/google/callback";

                options.SaveTokens = true;
                options.Scope.Add("profile");
                options.Scope.Add("email");
                options.ClaimActions.MapJsonKey("urn:google:picture", "picture", "url");

                options.CorrelationCookie.SameSite = SameSiteMode.None;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
                options.CorrelationCookie.HttpOnly = true;

                //options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            });
        }
    }
}