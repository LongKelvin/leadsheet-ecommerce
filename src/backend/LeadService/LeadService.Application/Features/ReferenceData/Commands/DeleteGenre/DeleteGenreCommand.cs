using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.DeleteGenre;

public record DeleteGenreCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

public class DeleteGenreCommandHandler : IRequestHandler<DeleteGenreCommand, bool>
{
    private readonly IGenreService _genreService;

    public DeleteGenreCommandHandler(IGenreService genreService)
    {
        _genreService = genreService;
    }

    public async Task<bool> Handle(DeleteGenreCommand request, CancellationToken cancellationToken)
    {
        var genre = await _genreService.GetByIdAsync(request.Id, cancellationToken);
        if (genre == null)
            return false;

        // Check if genre is in use before deletion
        var isInUse = await _genreService.IsGenreInUseAsync(request.Id, cancellationToken);
        if (isInUse)
            throw new InvalidOperationException("Cannot delete genre that is currently in use by lead sheets");

        await _genreService.DeleteAsync(request.Id, cancellationToken);
        return true;
    }
}