using LeadService.Domain.Exceptions;
using LeadService.Domain.Enums;

namespace LeadService.Domain.Entities;

/// <summary>
/// Junction entity for LeadSheet-Person many-to-many relationships
/// Supports multiple roles per person (composer, arranger, lyricist) on the same leadsheet
/// </summary>
public class LeadSheetPerson
{
    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid PersonId { get; private set; }
    public PersonRole Role { get; private set; }
    public bool IsPrimary { get; private set; }
    public string? ContributionNote { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Person Person { get; private set; } = null!;

    // Private constructor for EF Core
    private LeadSheetPerson() { }

    public static LeadSheetPerson Create(Guid leadSheetId, Guid personId, PersonRole role, bool isPrimary = false, string? contributionNote = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (personId == Guid.Empty)
            throw new DomainException("PersonId cannot be empty");

        return new LeadSheetPerson
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            PersonId = personId,
            Role = role,
            IsPrimary = isPrimary,
            ContributionNote = contributionNote?.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateContributionNote(string? contributionNote)
    {
        ContributionNote = contributionNote?.Trim();
    }

    public void SetAsPrimary()
    {
        IsPrimary = true;
    }

    public void SetAsSecondary()
    {
        IsPrimary = false;
    }

    public bool IsComposer => Role == PersonRole.Composer;
    public bool IsArranger => Role == PersonRole.Arranger;
    public bool IsLyricist => Role == PersonRole.Lyricist;
}