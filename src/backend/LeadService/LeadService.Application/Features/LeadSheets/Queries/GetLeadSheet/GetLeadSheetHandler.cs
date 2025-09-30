using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheet;

public class GetLeadSheetHandler : IRequestHandler<GetLeadSheetQuery, LeadSheetDto?>
{
    private readonly ILeadSheetRepository _repository;

    public GetLeadSheetHandler(ILeadSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<LeadSheetDto?> Handle(GetLeadSheetQuery request, CancellationToken cancellationToken)
    {
        var leadSheet = await _repository.GetByIdAsync(request.Id, cancellationToken);
        
        return leadSheet == null ? null : LeadSheetMapper.ToDto(leadSheet);
    }
}