using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.CreateGenre;

public record CreateGenreCommand : IRequest<GenreDto>
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int DisplayOrder { get; init; }
}

public class CreateGenreCommandHandler : IRequestHandler<CreateGenreCommand, GenreDto>
{
    private readonly IGenreService _genreService;

    public CreateGenreCommandHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task<GenreDto> Handle(CreateGenreCommand request, CancellationToken cancellationToken)
    {
        var genre = await _genreService.CreateAsync(
            request.Name, 
            request.Description, 
            null, // parentGenreId
            request.DisplayOrder, 
            cancellationToken);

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