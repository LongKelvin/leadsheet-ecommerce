// Ignore Spelling: Auth

using MediatR;

using Microsoft.Extensions.Configuration;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Queries;

using ConfigurationExtensions = UserService.Application.Extensions.ConfigurationExtensions;

namespace UserService.Application.Features.Auth.Handlers
{
    public class GetProviderClientIdQueryHandler(IConfiguration configuration)
     : IRequestHandler<GetProviderClientIdQuery, Result<string>>
    {
        public Task<Result<string>> Handle(GetProviderClientIdQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Provider))
            {
                return Task.FromResult(Result<string>.Failure("Provider is required."));
            }

            var provider = request.Provider.ToLowerInvariant();
            string? clientId = provider switch
            {
                "google" => ConfigurationExtensions.GetMappedEnvSecret(configuration, $"Authentication:{provider}:ClientId"),
                _ => null
            };

            if (string.IsNullOrEmpty(clientId))
            {
                return Task.FromResult(Result<string>.Failure($"Unsupported or missing client ID for provider '{request.Provider}'."));
            }

            return Task.FromResult(Result<string>.Success(clientId, "Operation succeeded"));
        }
    }
}