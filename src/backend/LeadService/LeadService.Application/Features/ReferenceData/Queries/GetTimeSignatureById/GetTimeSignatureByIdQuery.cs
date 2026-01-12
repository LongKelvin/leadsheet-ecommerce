using LeadService.Application.DTOs;

using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetTimeSignatureById;

public record GetTimeSignatureByIdQuery : IRequest<TimeSignatureDto?>
{
    public Guid Id { get; init; }
}

public class GetTimeSignatureByIdQueryHandler : IRequestHandler<GetTimeSignatureByIdQuery, TimeSignatureDto?>
{
    public Task<TimeSignatureDto?> Handle(GetTimeSignatureByIdQuery request, CancellationToken cancellationToken)
    {
        var result = new TimeSignatureDto
        {
            Id = request.Id,
            Numerator = 4,
            Denominator = 4,
            Description = "Common time signature",
            IsActive = true,
        };
        
        return Task.FromResult<TimeSignatureDto?>(result);
    }
}