using Microsoft.AspNetCore.Http;
using System.Net.Http.Headers;

namespace LeadService.Infrastructure.Services
{
    /// <summary>
    /// DelegatingHandler that propagates JWT tokens from incoming requests to outgoing HTTP calls.
    /// Ensures authentication context is maintained when LeadService calls FileStorageService.
    /// </summary>
    public class JwtTokenPropagationHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public JwtTokenPropagationHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, 
            CancellationToken cancellationToken)
        {
            // Extract JWT token from current HTTP context
            var httpContext = _httpContextAccessor.HttpContext;
            
            if (httpContext != null)
            {
                var authorizationHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
                
                if (!string.IsNullOrEmpty(authorizationHeader))
                {
                    // Propagate the Authorization header to the outgoing request
                    request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorizationHeader);
                }
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}