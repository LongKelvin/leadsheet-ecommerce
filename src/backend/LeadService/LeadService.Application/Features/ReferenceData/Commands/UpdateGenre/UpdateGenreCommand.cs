using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.UpdateGenre;

public record UpdateGenreCommand : IRequest<GenreDto>
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int DisplayOrder { get; init; }
}

public class UpdateGenreCommandHandler : IRequestHandler<UpdateGenreCommand, GenreDto>
{
    private readonly IGenreService _genreService;

    public UpdateGenreCommandHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task<GenreDto> Handle(UpdateGenreCommand request, CancellationToken cancellationToken)
    {
        var genre = await _genreService.UpdateAsync(
            request.Id,
            request.Name, 
            request.Description, 
            request.DisplayOrder, 
            cancellationToken);

        if (genre == null)
            throw new ArgumentException($"Genre with ID {request.Id} not found");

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