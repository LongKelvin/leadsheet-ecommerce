using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsPaginated;

public class GetLeadSheetsPaginatedHandler : IRequestHandler<GetLeadSheetsPaginatedQuery, IEnumerable<LeadSheetDto>>
{
    private readonly ILeadSheetRepository _repository;

    public GetLeadSheetsPaginatedHandler(ILeadSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<LeadSheetDto>> Handle(GetLeadSheetsPaginatedQuery request, CancellationToken cancellationToken)
    {
        var leadSheets = request.PublishedOnly 
            ? await _repository.GetPublishedAsync(request.PageNumber, request.PageSize, cancellationToken)
            : await _repository.GetAllPaginatedAsync(request.PageNumber, request.PageSize, cancellationToken);

        return leadSheets.Select(LeadSheetMapper.ToDto);
    }
}