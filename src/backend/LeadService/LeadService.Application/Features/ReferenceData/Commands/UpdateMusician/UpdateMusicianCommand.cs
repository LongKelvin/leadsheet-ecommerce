using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.UpdateMusician;

public record UpdateMusicianCommand : IRequest<MusicianDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Bio { get; init; }
    public int? BirthYear { get; init; }
    public int? DeathYear { get; init; }
    public string? Nationality { get; init; }
    public string? Website { get; init; }
    public bool IsComposer { get; init; }
    public bool IsArranger { get; init; }
    public bool IsProducer { get; init; }
}

public record UpdateMusicianStatusCommand : IRequest
{
    public Guid Id { get; init; }
    public bool IsActive { get; init; }
}

public class UpdateMusicianCommandHandler : IRequestHandler<UpdateMusicianCommand, MusicianDto>
{
    private readonly IPersonService _personService;

    public UpdateMusicianCommandHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<MusicianDto> Handle(UpdateMusicianCommand request, CancellationToken cancellationToken)
    {
        var person = await _personService.UpdateAsync(
            request.Id,
            request.Name,
            request.Bio,
            request.BirthYear,
            request.DeathYear,
            request.Nationality,
            request.Website,
            request.IsComposer,
            request.IsArranger,
            request.IsProducer,
            cancellationToken);

        if (person == null)
            throw new ArgumentException($"Musician with ID {request.Id} not found");

        return new MusicianDto
        {
            Id = person.Id,
            Name = person.Name,
            Bio = person.Bio,
            BirthYear = person.BirthYear,
            DeathYear = person.DeathYear,
            Nationality = person.Nationality,
            Website = person.Website,
            IsComposer = person.IsComposer,
            IsArranger = person.IsArranger,
            IsProducer = person.IsProducer,
            IsActive = person.IsActive
        };
    }
}

public class UpdateMusicianStatusCommandHandler : IRequestHandler<UpdateMusicianStatusCommand>
{
    private readonly IPersonService _personService;

    public UpdateMusicianStatusCommandHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task Handle(UpdateMusicianStatusCommand request, CancellationToken cancellationToken)
    {
        await _personService.SetActiveStatusAsync(request.Id, request.IsActive, cancellationToken);
    }
}