using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;

using OpenIddict.Abstractions;

using System.Text.Json;

using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Common.Models.Token;

using ConfigurationExtensions = UserService.Application.Extensions.ConfigurationExtensions;

namespace UserService.Application.Features.Auth.Commands;

public class AuthorizeExternalProviderCommand : IRequest<AuthorizeResult>
{
    public string Provider { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string? State { get; set; }
    public string ResponseType { get; set; } = string.Empty;
    public string? CodeChallenge { get; set; }
    public string? CodeChallengeMethod { get; set; }
    public HttpContext? HttpContext { get; set; }
}