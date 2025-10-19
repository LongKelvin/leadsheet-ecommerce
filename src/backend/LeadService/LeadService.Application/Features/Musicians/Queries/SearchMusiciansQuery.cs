using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.Musicians.Queries;

public record SearchMusiciansQuery(string Query, int Take = 10, int Skip = 0) : IRequest<List<MusicianDto>>;

public class SearchMusiciansQueryHandler : IRequestHandler<SearchMusiciansQuery, List<MusicianDto>>
{
    private readonly IPersonService _personService;

    public SearchMusiciansQueryHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<List<MusicianDto>> Handle(SearchMusiciansQuery request, CancellationToken cancellationToken)
    {
        var people = await _personService.SearchByNameAsync(request.Query, cancellationToken);
        
        // Apply pagination manually since service doesn't support it
        var pagedResults = people
            .Skip(request.Skip)
            .Take(request.Take);
        
        return pagedResults.Select(p => new MusicianDto
        {
            Id = p.Id,
            Name = p.Name,
            Bio = p.Bio,
            BirthYear = p.BirthYear,
            DeathYear = p.DeathYear,
            Nationality = p.Nationality,
            Website = p.Website,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();
    }
}