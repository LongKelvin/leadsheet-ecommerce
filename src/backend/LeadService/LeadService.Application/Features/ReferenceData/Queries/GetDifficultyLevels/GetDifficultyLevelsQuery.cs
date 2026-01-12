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

    public Task<IEnumerable<DifficultyLevelDto>> Handle(GetDifficultyLevelsQuery request, CancellationToken cancellationToken)
    {
        var difficultyLevels = EnumExtensions.GetAll<DifficultyLevel>().ToList();

        var result = difficultyLevels.Select((dl, index) => new DifficultyLevelDto
        {
            Id = new Guid($"{(int)dl:00000000}-0000-0000-0000-000000000000"), // Use enum value as consistent ID
            Name = dl.ToString(),
            Description = GetDifficultyDescription(dl),
            Level = (int)dl,
            IsActive = true,
            DisplayOrder = (int)dl
        });
        
        return Task.FromResult(result);
    }

    private static string GetDifficultyDescription(DifficultyLevel level)
    {
        return level switch
        {
            DifficultyLevel.Beginner => "Suitable for beginners with basic musical knowledge",
            DifficultyLevel.Intermediate => "For players with some experience and moderate skill level",
            DifficultyLevel.Advanced => "Challenging pieces requiring advanced technical skills",
            DifficultyLevel.Professional => "Expert-level compositions for professional musicians",
            _ => level.ToString()
        };
    }
}