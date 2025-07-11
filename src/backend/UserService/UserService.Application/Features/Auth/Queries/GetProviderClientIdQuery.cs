// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Auth.Queries
{
    public record GetProviderClientIdQuery(string Provider) : IRequest<Result<string>>;

}
