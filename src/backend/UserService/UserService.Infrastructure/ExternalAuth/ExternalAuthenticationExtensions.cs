// Ignore Spelling: Auth

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using System.Security.Claims;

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

            // get user information endpoint from config or use default
            var userInformationEndpoint = googleSection["UserInformationEndpoint"] ?? "https://www.googleapis.com/oauth2/v3/userinfo";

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

                // Use default Google authorization endpoint
                // options.CallbackPath = "/signin-google";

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

                //options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            });
        }
    }
}