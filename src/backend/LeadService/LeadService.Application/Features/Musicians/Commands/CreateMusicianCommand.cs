using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;

using MediatR;

namespace LeadService.Application.Features.Musicians.Commands;

public record CreateMusicianCommand(
    string Name,
    string? Bio = null,
    int? BirthYear = null,
    int? DeathYear = null,
    string? Nationality = null,
    string? Website = null
) : IRequest<MusicianDto>;

public class CreateMusicianCommandHandler : IRequestHandler<CreateMusicianCommand, MusicianDto>
{
    private readonly IPersonService _personService;

    public CreateMusicianCommandHandler(IPersonService personService)
    {
        _personService = personService;
    }

    public async Task<MusicianDto> Handle(CreateMusicianCommand request, CancellationToken cancellationToken)
    {
        // Check if musician already exists
        var existingMusician = await _personService.GetByNameAsync(request.Name, cancellationToken);

        if (existingMusician != null)
        {
            return new MusicianDto
            {
                Id = existingMusician.Id,
                Name = existingMusician.Name,
                Bio = existingMusician.Bio,
                BirthYear = existingMusician.BirthYear,
                DeathYear = existingMusician.DeathYear,
                Nationality = existingMusician.Nationality,
                Website = existingMusician.Website,
                CreatedAt = existingMusician.CreatedAt,
                UpdatedAt = existingMusician.UpdatedAt
            };
        }

        // Create new musician using service
        var musician = await _personService.CreateAsync(
            request.Name,
            request.Bio,
            request.BirthYear,
            request.DeathYear,
            request.Nationality,
            request.Website,
            true,  // IsComposer
            true,  // IsArranger,
            true,  // IsProducer,
            cancellationToken
        );

        return new MusicianDto
        {
            Id = musician.Id,
            Name = musician.Name,
            Bio = musician.Bio,
            BirthYear = musician.BirthYear,
            DeathYear = musician.DeathYear,
            Nationality = musician.Nationality,
            Website = musician.Website,
            CreatedAt = musician.CreatedAt,
            UpdatedAt = musician.UpdatedAt
        };
    }
}