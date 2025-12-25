using LeadService.Domain.Exceptions;

namespace LeadService.Domain.ValueObjects;

public class MusicalKey : IEquatable<MusicalKey>
{
    public string Value { get; }

    private MusicalKey(string value)
    {
        Value = value;
    }

    public static MusicalKey Create(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new DomainException("Musical key cannot be null or empty");

        var normalizedKey = key.Trim();
        if (!IsValidKey(normalizedKey))
            throw new DomainException($"Invalid musical key: {key}");

        return new MusicalKey(normalizedKey);
    }

    private static bool IsValidKey(string key)
    {
        var validKeys = new[]
        {
            // Major keys
            "C", "C#", "Db", "D", "D#", "Eb", "E", "F", "F#", "Gb", "G", "G#", "Ab", "A", "A#", "Bb", "B",
            "C Major", "C# Major", "Db Major", "D Major", "D# Major", "Eb Major", "E Major", "F Major", 
            "F# Major", "Gb Major", "G Major", "G# Major", "Ab Major", "A Major", "A# Major", "Bb Major", "B Major",
            
            // Minor keys
            "C Minor", "C# Minor", "Db Minor", "D Minor", "D# Minor", "Eb Minor", "E Minor", "F Minor",
            "F# Minor", "Gb Minor", "G Minor", "G# Minor", "Ab Minor", "A Minor", "A# Minor", "Bb Minor", "B Minor",
            
            // Short forms
            "Cm", "C#m", "Dbm", "Dm", "D#m", "Ebm", "Em", "Fm", "F#m", "Gbm", "Gm", "G#m", "Abm", "Am", "A#m", "Bbm", "Bm"
        };

        return validKeys.Contains(key, StringComparer.OrdinalIgnoreCase);
    }

    public bool IsMajor => Value.Contains("Major", StringComparison.OrdinalIgnoreCase) || 
                           (!Value.Contains("Minor", StringComparison.OrdinalIgnoreCase) && !Value.EndsWith("m"));

    public bool IsMinor => !IsMajor;

    public override string ToString() => Value;

    public bool Equals(MusicalKey? other)
    {
        return other != null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => Equals(obj as MusicalKey);

    public override int GetHashCode() => Value.ToLowerInvariant().GetHashCode();

    public static bool operator ==(MusicalKey? left, MusicalKey? right) => 
        left?.Equals(right) ?? right is null;

    public static bool operator !=(MusicalKey? left, MusicalKey? right) => !(left == right);

    public static implicit operator string(MusicalKey key) => key.Value;
}