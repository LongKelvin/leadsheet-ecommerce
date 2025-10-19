using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.UpdateMusicalKey;

public record UpdateMusicalKeyCommand : IRequest<MusicalKeyDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string KeyLetter { get; init; } = string.Empty;
    public string Mode { get; init; } = string.Empty;
    public int SharpsFlats { get; init; }
}

public record UpdateMusicalKeyStatusCommand : IRequest
{
    public Guid Id { get; init; }
    public bool IsActive { get; init; }
}

public class UpdateMusicalKeyCommandHandler : IRequestHandler<UpdateMusicalKeyCommand, MusicalKeyDto>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public UpdateMusicalKeyCommandHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<MusicalKeyDto> Handle(UpdateMusicalKeyCommand request, CancellationToken cancellationToken)
    {
        var musicalKey = await _musicalKeyService.UpdateAsync(
            request.Id,
            request.KeyLetter,
            request.Mode,
            request.SharpsFlats,
            cancellationToken);

        if (musicalKey == null)
            throw new ArgumentException($"Musical key with ID {request.Id} not found");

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

public class UpdateMusicalKeyStatusCommandHandler : IRequestHandler<UpdateMusicalKeyStatusCommand>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public UpdateMusicalKeyStatusCommandHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task Handle(UpdateMusicalKeyStatusCommand request, CancellationToken cancellationToken)
    {
        var musicalKey = await _musicalKeyService.GetByIdAsync(request.Id, cancellationToken);
        if (musicalKey == null)
            throw new ArgumentException($"Musical key with ID {request.Id} not found");

        await _musicalKeyService.SetActiveStatusAsync(request.Id, request.IsActive, cancellationToken);
    }
}