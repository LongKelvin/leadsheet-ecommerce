using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetGenreById;

public record GetGenreByIdQuery : IRequest<GenreDto?>
{
    public Guid Id { get; init; }
}

public class GetGenreByIdQueryHandler : IRequestHandler<GetGenreByIdQuery, GenreDto?>
{
    private readonly IGenreService _genreService;

    public GetGenreByIdQueryHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task<GenreDto?> Handle(GetGenreByIdQuery request, CancellationToken cancellationToken)
    {
        var genre = await _genreService.GetByIdAsync(request.Id, cancellationToken);
        
        if (genre == null)
            return null;

        return new GenreDto
        {
            Id = genre.Id,
            Name = genre.Name,
            Description = genre.Description,
            IsActive = genre.IsActive,
            DisplayOrder = genre.DisplayOrder
        };
    }
}