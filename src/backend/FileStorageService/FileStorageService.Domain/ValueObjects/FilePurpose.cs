namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents the purpose/type of a file with business rules.
/// </summary>
public sealed record FilePurpose
{
    public string Value { get; }
    public bool IsReplaceable { get; }
    public bool IsTemporary { get; }
    public TimeSpan? ExpireAfter { get; }

    public FilePurpose(string value, bool isReplaceable, bool isTemporary, TimeSpan? expireAfter)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("File purpose cannot be null or empty.", nameof(value));

        Value = value.ToLowerInvariant();
        IsReplaceable = isReplaceable;
        IsTemporary = isTemporary;
        ExpireAfter = expireAfter;
    }

    public bool IsExpired(DateTime createdAt)
    {
        return IsTemporary && ExpireAfter.HasValue && 
               DateTime.UtcNow > createdAt.Add(ExpireAfter.Value);
    }

    public override string ToString() => Value;

    public static implicit operator string(FilePurpose purpose) => purpose.Value;
}

/// <summary>
/// Well-known file purposes with their business rules.
/// </summary>
public static class FilePurposes
{
    // UserService boundary
    public static readonly FilePurpose Avatar = new("avatar", 
        isReplaceable: true, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose Audio = new("audio", 
        isReplaceable: false, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose Midi = new("midi", 
        isReplaceable: false, isTemporary: false, expireAfter: null);

    // LeadService boundary
    public static readonly FilePurpose MainScore = new("main", 
        isReplaceable: false, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose WatermarkedCopy = new("watermarked", 
        isReplaceable: true, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose PreviewImage = new("preview-image", 
        isReplaceable: true, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose PreviewPdf = new("preview-pdf", 
        isReplaceable: true, isTemporary: false, expireAfter: null);

    // ProductService boundary
    public static readonly FilePurpose ProductImage = new("image", 
        isReplaceable: true, isTemporary: false, expireAfter: null);
    
    public static readonly FilePurpose DemoAudio = new("demo-audio", 
        isReplaceable: true, isTemporary: false, expireAfter: null);

    // OrderService boundary
    public static readonly FilePurpose OrderDelivery = new("delivery", 
        isReplaceable: false, isTemporary: false, expireAfter: null);

    // General purposes
    public static readonly FilePurpose TempUpload = new("temp", 
        isReplaceable: false, isTemporary: true, expireAfter: TimeSpan.FromHours(1));
    
    public static readonly FilePurpose Backup = new("backup", 
        isReplaceable: false, isTemporary: true, expireAfter: TimeSpan.FromDays(30));

    public static readonly IReadOnlyList<FilePurpose> KnownPurposes = new[]
    {
        Avatar, Audio, Midi, MainScore, WatermarkedCopy, PreviewImage, PreviewPdf,
        ProductImage, DemoAudio, OrderDelivery, TempUpload, Backup
    };

    public static FilePurpose FromValue(string value)
    {
        var purpose = KnownPurposes.FirstOrDefault(p => p.Value.Equals(value?.ToLowerInvariant()));
        return purpose ?? throw new ArgumentException($"Unknown file purpose: {value}");
    }

    public static bool IsKnownPurpose(string value)
    {
        return KnownPurposes.Any(p => p.Value.Equals(value?.ToLowerInvariant()));
    }
}
