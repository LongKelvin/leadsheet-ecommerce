using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries;

public record GetMusicalKeysQuery : IRequest<List<MusicalKeyDto>>;

public class GetMusicalKeysQueryHandler : IRequestHandler<GetMusicalKeysQuery, List<MusicalKeyDto>>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public GetMusicalKeysQueryHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<List<MusicalKeyDto>> Handle(GetMusicalKeysQuery request, CancellationToken cancellationToken)
    {
        var keys = await _musicalKeyService.GetAllAsync(includeInactive: false, cancellationToken);
        
        return keys
            .OrderBy(k => k.Name)
            .Select(k => new MusicalKeyDto
            {
                Id = k.Id,
                Name = k.Name,
                KeyLetter = k.KeyLetter,
                Mode = k.Mode,
                SharpsFlats = k.SharpsFlats,
                IsActive = k.IsActive
            })
            .ToList();
    }
}