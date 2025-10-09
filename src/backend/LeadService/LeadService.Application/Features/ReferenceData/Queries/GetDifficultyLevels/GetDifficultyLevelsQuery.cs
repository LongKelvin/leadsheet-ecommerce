using LeadService.Application.DTOs;
using LeadService.Domain.Enums;

using MediatR;

using Shared.Common.Extensions;

namespace LeadService.Application.Features.ReferenceData.Queries.GetDifficultyLevels;

public record GetDifficultyLevelsQuery : IRequest<IEnumerable<DifficultyLevelDto>>
{
    public bool IncludeInactive { get; init; } = false;
}

public class GetDifficultyLevelsQueryHandler : IRequestHandler<GetDifficultyLevelsQuery, IEnumerable<DifficultyLevelDto>>
{
    public GetDifficultyLevelsQueryHandler()
    {
    }

    public async Task<IEnumerable<DifficultyLevelDto>> Handle(GetDifficultyLevelsQuery request, CancellationToken cancellationToken)
    {
        var difficultyLevels = EnumExtensions.GetAll<DifficultyLevel>().ToList();

        return difficultyLevels.Select(dl => new DifficultyLevelDto
        {
            Id = Guid.NewGuid(), // Assuming DifficultyLevel enum does not have an ID, generating a new one
            Name = dl.ToString(),
            Description = dl.ToString(),
            IsActive = true,
        });
    }
}