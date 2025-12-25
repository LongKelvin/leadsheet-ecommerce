using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.DeleteMusicalKey;

public record DeleteMusicalKeyCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

public class DeleteMusicalKeyCommandHandler : IRequestHandler<DeleteMusicalKeyCommand, bool>
{
    private readonly IMusicalKeyService _musicalKeyService;

    public DeleteMusicalKeyCommandHandler(IMusicalKeyService musicalKeyService)
    {
        _musicalKeyService = musicalKeyService;
    }

    public async Task<bool> Handle(DeleteMusicalKeyCommand request, CancellationToken cancellationToken)
    {
        var musicalKey = await _musicalKeyService.GetByIdAsync(request.Id, cancellationToken);
        if (musicalKey == null)
            return false;

        // Check if musical key is in use before deletion
        var isInUse = await _musicalKeyService.IsMusicalKeyInUseAsync(request.Id, cancellationToken);
        if (isInUse)
            throw new InvalidOperationException("Cannot delete musical key that is currently in use by lead sheets");

        await _musicalKeyService.DeleteAsync(request.Id, cancellationToken);
        return true;
    }
}