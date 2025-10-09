using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.UpdateGenre;

public record UpdateGenreStatusCommand : IRequest
{
    public Guid Id { get; init; }
    public bool IsActive { get; init; }
}

public class UpdateGenreStatusCommandHandler : IRequestHandler<UpdateGenreStatusCommand>
{
    private readonly IGenreService _genreService;

    public UpdateGenreStatusCommandHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task Handle(UpdateGenreStatusCommand request, CancellationToken cancellationToken)
    {
        var genre = await _genreService.GetByIdAsync(request.Id, cancellationToken);
        if (genre == null)
            throw new ArgumentException($"Genre with ID {request.Id} not found");

        await _genreService.SetActiveStatusAsync(request.Id, request.IsActive, cancellationToken);
    }
}