using LeadService.Application.DTOs;

using MediatR;

namespace LeadService.Application.Features.ReferenceData.Queries.GetTimeSignatures;

public record GetTimeSignaturesQuery : IRequest<IEnumerable<TimeSignatureDto>>
{
    public bool IncludeInactive { get; init; } = false;
}

public class GetTimeSignaturesQueryHandler : IRequestHandler<GetTimeSignaturesQuery, IEnumerable<TimeSignatureDto>>
{


    public Task<IEnumerable<TimeSignatureDto>> Handle(GetTimeSignaturesQuery request, CancellationToken cancellationToken)
    {
        var timeSignatures = CreateTimeSignature();

        var result = timeSignatures.Select(ts => new TimeSignatureDto
        {
            Id = ts.Id,
            Numerator = ts.Numerator,
            Denominator = ts.Denominator,
            Description = ts.Description,
            IsActive = ts.IsActive,
            DisplayOrder = ts.DisplayOrder
        });
        
        return Task.FromResult(result);
    }

    public List<TimeSignatureDto> CreateTimeSignature()
    {
        return
    [
        // Simple meters
        new() { Id = Guid.NewGuid(), Numerator = 2, Denominator = 4, Description = "2/4 � March time", IsActive = true, DisplayOrder = 1 },
        new() { Id = Guid.NewGuid(), Numerator = 3, Denominator = 4, Description = "3/4 � Waltz time", IsActive = true, DisplayOrder = 2 },
        new() { Id = Guid.NewGuid(), Numerator = 4, Denominator = 4, Description = "4/4 � Common time", IsActive = true, DisplayOrder = 3 },

        // Compound meters
        new() { Id = Guid.NewGuid(), Numerator = 6, Denominator = 8, Description = "6/8 � Compound duple (jig feel)", IsActive = true, DisplayOrder = 4 },
        new() { Id = Guid.NewGuid(), Numerator = 9, Denominator = 8, Description = "9/8 � Compound triple", IsActive = true, DisplayOrder = 5 },
        new() { Id = Guid.NewGuid(), Numerator = 12, Denominator = 8, Description = "12/8 � Compound quadruple (shuffle)", IsActive = true, DisplayOrder = 6 },

        // Cut/common time variants
        new() { Id = Guid.NewGuid(), Numerator = 2, Denominator = 2, Description = "2/2 � Cut time (alla breve)", IsActive = true, DisplayOrder = 7 },

        // Simple odd meters
        new() { Id = Guid.NewGuid(), Numerator = 5, Denominator = 4, Description = "5/4 � Odd time (Take Five)", IsActive = true, DisplayOrder = 8 },
        new() { Id = Guid.NewGuid(), Numerator = 7, Denominator = 4, Description = "7/4 � Complex odd time", IsActive = true, DisplayOrder = 9 },

        // Compound odd meters
        new() { Id = Guid.NewGuid(), Numerator = 5, Denominator = 8, Description = "5/8 � Irregular (2+3 or 3+2 feel)", IsActive = true, DisplayOrder = 10 },
        new() { Id = Guid.NewGuid(), Numerator = 7, Denominator = 8, Description = "7/8 � Irregular (2+2+3, etc.)", IsActive = true, DisplayOrder = 11 },
        new() { Id = Guid.NewGuid(), Numerator = 11, Denominator = 8, Description = "11/8 � Complex irregular", IsActive = true, DisplayOrder = 12 },

        // Rare and modern experimental meters
        new() { Id = Guid.NewGuid(), Numerator = 13, Denominator = 8, Description = "13/8 � Progressive/odd time", IsActive = false, DisplayOrder = 13 },
        new() { Id = Guid.NewGuid(), Numerator = 15, Denominator = 16, Description = "15/16 � Modern complex rhythm", IsActive = false, DisplayOrder = 14 }
    ];
    }

}