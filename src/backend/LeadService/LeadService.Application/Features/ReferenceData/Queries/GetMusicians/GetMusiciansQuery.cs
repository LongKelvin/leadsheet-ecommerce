using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetMusicians;

public record GetMusiciansQuery : IRequest<IEnumerable<MusicianDto>>
{
    public bool IncludeInactive { get; init; } = false;
    public bool? IsComposer { get; init; }
    public bool? IsArranger { get; init; }
    public bool? IsProducer { get; init; }
}

public class GetMusiciansQueryHandler : IRequestHandler<GetMusiciansQuery, IEnumerable<MusicianDto>>
{
    private readonly IPersonService _personService;

    public GetMusiciansQueryHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<IEnumerable<MusicianDto>> Handle(GetMusiciansQuery request, CancellationToken cancellationToken)
    {
        var people = await _personService.GetAllAsync(request.IncludeInactive, cancellationToken);

        // Apply filters based on roles
        if (request.IsComposer.HasValue)
            people = people.Where(p => p.IsComposer == request.IsComposer.Value);
        
        if (request.IsArranger.HasValue)
            people = people.Where(p => p.IsArranger == request.IsArranger.Value);
        
        if (request.IsProducer.HasValue)
            people = people.Where(p => p.IsProducer == request.IsProducer.Value);

        return people.Select(p => new MusicianDto
        {
            Id = p.Id,
            Name = p.Name,
            Bio = p.Bio,
            BirthYear = p.BirthYear,
            DeathYear = p.DeathYear,
            Nationality = p.Nationality,
            Website = p.Website,
            IsComposer = p.IsComposer,
            IsArranger = p.IsArranger,
            IsProducer = p.IsProducer,
            IsActive = p.IsActive
        });
    }
}