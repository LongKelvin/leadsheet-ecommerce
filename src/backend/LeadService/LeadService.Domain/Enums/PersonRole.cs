namespace LeadService.Domain.Enums;

/// <summary>
/// Person role in leadsheet creation and production
/// Used in LeadSheetPerson relationship entity
/// </summary>
public enum PersonRole
{
    Composer = 1,
    Arranger = 2,
    Lyricist = 3,
    Producer = 4,
    Publisher = 5
}