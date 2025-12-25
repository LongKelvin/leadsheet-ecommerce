using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetGenres;

public record GetGenresQuery : IRequest<List<GenreDto>>
{
    public bool IncludeInactive { get; init; } = false;
}

public class GetGenresQueryHandler : IRequestHandler<GetGenresQuery, List<GenreDto>>
{
    private readonly IGenreService _genreService;

    public GetGenresQueryHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task<List<GenreDto>> Handle(GetGenresQuery request, CancellationToken cancellationToken)
    {
        var genres = await _genreService.GetAllAsync(includeInactive: request.IncludeInactive, cancellationToken);
        
        return genres
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .Select(g => new GenreDto
            {
                Id = g.Id,
                Name = g.Name,
                Description = g.Description,
                IsActive = g.IsActive,
                DisplayOrder = g.DisplayOrder
            })
            .ToList();
    }
}