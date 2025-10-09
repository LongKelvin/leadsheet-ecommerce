using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetMusicianById;

public record GetMusicianByIdQuery : IRequest<MusicianDto?>
{
    public Guid Id { get; init; }
}

public class GetMusicianByIdQueryHandler : IRequestHandler<GetMusicianByIdQuery, MusicianDto?>
{
    private readonly IPersonService _personService;

    public GetMusicianByIdQueryHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<MusicianDto?> Handle(GetMusicianByIdQuery request, CancellationToken cancellationToken)
    {
        var person = await _personService.GetByIdAsync(request.Id, cancellationToken);

        if (person == null)
            return null;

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