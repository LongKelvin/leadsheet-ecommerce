using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Musical Key entity for standardized key signatures
/// Replaces string-based key signatures with proper validation and relationships
/// </summary>
public class MusicalKey
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty; // "C Major", "F# Minor"
    public string KeyLetter { get; private set; } = string.Empty; // "C", "F#"
    public string Mode { get; private set; } = string.Empty; // "Major", "Minor"
    public int SharpsFlats { get; private set; } // -7 to +7 (flats negative, sharps positive)
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }

    // Private constructor for EF Core
    private MusicalKey() { }

    public static MusicalKey Create(string keyLetter, string mode, int sharpsFlats)
    {
        if (string.IsNullOrWhiteSpace(keyLetter))
            throw new DomainException("Key letter cannot be null or empty");

        if (string.IsNullOrWhiteSpace(mode))
            throw new DomainException("Mode cannot be null or empty");

        if (sharpsFlats < -7 || sharpsFlats > 7)
            throw new DomainException("Sharps/flats must be between -7 and +7");

        var validKeyLetters = new[] { "C", "C#", "Db", "D", "D#", "Eb", "E", "F", "F#", "Gb", "G", "G#", "Ab", "A", "A#", "Bb", "B" };
        if (!validKeyLetters.Contains(keyLetter))
            throw new DomainException($"Invalid key letter: {keyLetter}");

        var validModes = new[] { "Major", "Minor", "Dorian", "Phrygian", "Lydian", "Mixolydian", "Locrian" };
        if (!validModes.Contains(mode))
            throw new DomainException($"Invalid mode: {mode}");

        var name = $"{keyLetter} {mode}";

        var musicalKey = new MusicalKey
        {
            Id = Guid.NewGuid(),
            Name = name,
            KeyLetter = keyLetter.Trim(),
            Mode = mode.Trim(),
            SharpsFlats = sharpsFlats,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        return musicalKey;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public bool IsMajor => Mode == "Major";
    public bool IsMinor => Mode == "Minor";
    public bool HasSharps => SharpsFlats > 0;
    public bool HasFlats => SharpsFlats < 0;
    public bool IsNatural => SharpsFlats == 0;

    public string GetAccidentalDescription()
    {
        return SharpsFlats switch
        {
            > 0 => $"{SharpsFlats} sharp{(SharpsFlats > 1 ? "s" : "")}",
            < 0 => $"{Math.Abs(SharpsFlats)} flat{(Math.Abs(SharpsFlats) > 1 ? "s" : "")}",
            0 => "no accidentals"
        };
    }

    // Static factory methods for common keys
    public static MusicalKey CMajor() => Create("C", "Major", 0);
    public static MusicalKey GMajor() => Create("G", "Major", 1);
    public static MusicalKey DMajor() => Create("D", "Major", 2);
    public static MusicalKey AMajor() => Create("A", "Major", 3);
    public static MusicalKey EMajor() => Create("E", "Major", 4);
    public static MusicalKey BMajor() => Create("B", "Major", 5);
    public static MusicalKey FSharpMajor() => Create("F#", "Major", 6);
    public static MusicalKey CSharpMajor() => Create("C#", "Major", 7);

    public static MusicalKey FMajor() => Create("F", "Major", -1);
    public static MusicalKey BbMajor() => Create("Bb", "Major", -2);
    public static MusicalKey EbMajor() => Create("Eb", "Major", -3);
    public static MusicalKey AbMajor() => Create("Ab", "Major", -4);
    public static MusicalKey DbMajor() => Create("Db", "Major", -5);
    public static MusicalKey GbMajor() => Create("Gb", "Major", -6);
    public static MusicalKey CbMajor() => Create("Cb", "Major", -7);

    public static MusicalKey AMinor() => Create("A", "Minor", 0);
    public static MusicalKey EMinor() => Create("E", "Minor", 1);
    public static MusicalKey BMinor() => Create("B", "Minor", 2);
    public static MusicalKey FSharpMinor() => Create("F#", "Minor", 3);
    public static MusicalKey CSharpMinor() => Create("C#", "Minor", 4);
    public static MusicalKey GSharpMinor() => Create("G#", "Minor", 5);
    public static MusicalKey DSharpMinor() => Create("D#", "Minor", 6);
    public static MusicalKey ASharpMinor() => Create("A#", "Minor", 7);

    public static MusicalKey DMinor() => Create("D", "Minor", -1);
    public static MusicalKey GMinor() => Create("G", "Minor", -2);
    public static MusicalKey CMinor() => Create("C", "Minor", -3);
    public static MusicalKey FMinor() => Create("F", "Minor", -4);
    public static MusicalKey BbMinor() => Create("Bb", "Minor", -5);
    public static MusicalKey EbMinor() => Create("Eb", "Minor", -6);
    public static MusicalKey AbMinor() => Create("Ab", "Minor", -7);
}