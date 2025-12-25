using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.CreateMusicalKey;

public record CreateMusicalKeyCommand : IRequest<MusicalKeyDto>
{
    public string Name { get; init; } = string.Empty;
    public string KeyLetter { get; init; } = string.Empty;
    public string Mode { get; init; } = string.Empty;
    public int SharpsFlats { get; init; }
}

public class CreateMusicalKeyCommandHandler : IRequestHandler<CreateMusicalKeyCommand, MusicalKeyDto>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public CreateMusicalKeyCommandHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<MusicalKeyDto> Handle(CreateMusicalKeyCommand request, CancellationToken cancellationToken)
    {
        var musicalKey = await _musicalKeyService.CreateAsync(
            request.KeyLetter,
            request.Mode,
            request.SharpsFlats,
            cancellationToken);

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