using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.DeleteLeadSheet;

public class DeleteLeadSheetHandler : IRequestHandler<DeleteLeadSheetCommand, bool>
{
    private readonly ILeadSheetRepository _repository;

    public DeleteLeadSheetHandler(ILeadSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(DeleteLeadSheetCommand request, CancellationToken cancellationToken)
    {
        return await _repository.DeleteAsync(request.Id, cancellationToken);
    }
}