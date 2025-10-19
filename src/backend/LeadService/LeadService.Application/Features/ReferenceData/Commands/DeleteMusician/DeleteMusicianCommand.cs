using LeadService.Application.Interfaces;
using MediatR;

namespace LeadService.Application.Features.ReferenceData.Commands.DeleteMusician;

public record DeleteMusicianCommand : IRequest<bool>
{
    public Guid Id { get; init; }
}

public class DeleteMusicianCommandHandler : IRequestHandler<DeleteMusicianCommand, bool>
{
    private readonly IPersonService _personService;

    public DeleteMusicianCommandHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<bool> Handle(DeleteMusicianCommand request, CancellationToken cancellationToken)
    {
        // Check if musician is in use
        var isInUse = await _personService.IsPersonInUseAsync(request.Id, cancellationToken);
        if (isInUse)
        {
            throw new InvalidOperationException("Cannot delete musician as they are currently associated with one or more leadsheets");
        }

        return await _personService.DeleteAsync(request.Id, cancellationToken);
    }
}