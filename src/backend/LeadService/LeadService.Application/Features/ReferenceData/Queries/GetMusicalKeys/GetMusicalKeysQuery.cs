using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetMusicalKeys;

public record GetMusicalKeysQuery : IRequest<List<MusicalKeyDto>>
{
    public bool IncludeInactive { get; init; } = false;
}

public record GetMusicalKeyByIdQuery : IRequest<MusicalKeyDto?>
{
    public Guid Id { get; init; }
}

public record GetMusicalKeysByModeQuery : IRequest<List<MusicalKeyDto>>
{
    public string Mode { get; init; } = string.Empty;
}

public class GetMusicalKeysQueryHandler : IRequestHandler<GetMusicalKeysQuery, List<MusicalKeyDto>>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public GetMusicalKeysQueryHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<List<MusicalKeyDto>> Handle(GetMusicalKeysQuery request, CancellationToken cancellationToken)
    {
        var musicalKeys = await _musicalKeyService.GetAllAsync(includeInactive: request.IncludeInactive, cancellationToken);
        
        return musicalKeys
            .OrderBy(k => k.KeyLetter)
            .ThenBy(k => k.Mode)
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

public class GetMusicalKeyByIdQueryHandler : IRequestHandler<GetMusicalKeyByIdQuery, MusicalKeyDto?>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public GetMusicalKeyByIdQueryHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<MusicalKeyDto?> Handle(GetMusicalKeyByIdQuery request, CancellationToken cancellationToken)
    {
        var musicalKey = await _musicalKeyService.GetByIdAsync(request.Id, cancellationToken);
        
        if (musicalKey == null)
            return null;

        return new MusicalKeyDto
        {
            Id = musicalKey.Id,
            Name = musicalKey.Name,
            KeyLetter = musicalKey.KeyLetter,
            Mode = musicalKey.Mode,
            SharpsFlats = musicalKey.SharpsFlats,
            IsActive = musicalKey.IsActive
        };
    }
}

public class GetMusicalKeysByModeQueryHandler : IRequestHandler<GetMusicalKeysByModeQuery, List<MusicalKeyDto>>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public GetMusicalKeysByModeQueryHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<List<MusicalKeyDto>> Handle(GetMusicalKeysByModeQuery request, CancellationToken cancellationToken)
    {
        var musicalKeys = await _musicalKeyService.GetAllAsync(includeInactive: false, cancellationToken);
        
        return musicalKeys
            .Where(k => string.Equals(k.Mode, request.Mode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k.KeyLetter)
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