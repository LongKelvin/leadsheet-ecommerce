using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeadService.Infrastructure.Services;

/// <summary>
/// Service implementation for MusicalKey management operations
/// </summary>
public class MusicalKeyService : IMusicalKeyService
{
    private readonly LeadServiceDbContext _context;
    private readonly ILogger<MusicalKeyService> _logger;

    public MusicalKeyService(LeadServiceDbContext context, ILogger<MusicalKeyService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MusicalKey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .FirstOrDefaultAsync(mk => mk.Id == id, cancellationToken);
    }

    public async Task<MusicalKey?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .FirstOrDefaultAsync(mk => mk.Name == name, cancellationToken);
    }

    public async Task<IEnumerable<MusicalKey>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.MusicalKeys.AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(mk => mk.IsActive);
        }

        return await query
            .OrderBy(mk => mk.Mode)
            .ThenBy(mk => mk.SharpsFlats)
            .ThenBy(mk => mk.KeyLetter)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MusicalKey>> GetMajorKeysAsync(CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .Where(mk => mk.Mode == "Major" && mk.IsActive)
            .OrderBy(mk => mk.SharpsFlats)
            .ThenBy(mk => mk.KeyLetter)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MusicalKey>> GetMinorKeysAsync(CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .Where(mk => mk.Mode == "Minor" && mk.IsActive)
            .OrderBy(mk => mk.SharpsFlats)
            .ThenBy(mk => mk.KeyLetter)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MusicalKey>> GetKeysByAccidentalsAsync(int sharpsFlats, CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .Where(mk => mk.SharpsFlats == sharpsFlats && mk.IsActive)
            .OrderBy(mk => mk.Mode)
            .ThenBy(mk => mk.KeyLetter)
            .ToListAsync(cancellationToken);
    }

    public async Task<MusicalKey> CreateAsync(string keyLetter, string mode, int sharpsFlats, CancellationToken cancellationToken = default)
    {
        var musicalKey = MusicalKey.Create(keyLetter, mode, sharpsFlats);

        _context.MusicalKeys.Add(musicalKey);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created musical key {KeyName} with ID {KeyId}", musicalKey.Name, musicalKey.Id);
        return musicalKey;
    }

    public async Task ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var musicalKey = await GetByIdAsync(id, cancellationToken);
        if (musicalKey == null)
        {
            throw new InvalidOperationException($"Musical key with ID {id} not found");
        }

        musicalKey.Activate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Activated musical key {KeyName} with ID {KeyId}", musicalKey.Name, musicalKey.Id);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var musicalKey = await GetByIdAsync(id, cancellationToken);
        if (musicalKey == null)
        {
            throw new InvalidOperationException($"Musical key with ID {id} not found");
        }

        musicalKey.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deactivated musical key {KeyName} with ID {KeyId}", musicalKey.Name, musicalKey.Id);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var musicalKey = await GetByIdAsync(id, cancellationToken);
        if (musicalKey == null)
        {
            return false;
        }

        // Check if musical key is used by any lead sheets
        var isUsed = await _context.LeadSheets.AnyAsync(ls => ls.MusicalKeyId == id, cancellationToken);
        if (isUsed)
        {
            _logger.LogWarning("Cannot delete musical key {KeyName} with ID {KeyId} - it is used by lead sheets", musicalKey.Name, id);
            return false;
        }

        _context.MusicalKeys.Remove(musicalKey);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted musical key {KeyName} with ID {KeyId}", musicalKey.Name, musicalKey.Id);
        return true;
    }

    public async Task<bool> ExistsAsync(string keyLetter, string mode, CancellationToken cancellationToken = default)
    {
        return await _context.MusicalKeys
            .AnyAsync(mk => mk.KeyLetter == keyLetter && mk.Mode == mode, cancellationToken);
    }

    /// <summary>
    /// Finds a musical key by various input formats like "c", "C Major", "cmajor", "em", "A minor", etc.
    /// </summary>
    public async Task<MusicalKey?> GetByKeySignatureAsync(string keySignature, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keySignature))
            return null;

        var keySignatureTrimmed = keySignature.Trim();

        // Try exact name match first (e.g., "C Major", "A Minor")
        var musicalKey = await GetByNameAsync(keySignatureTrimmed, cancellationToken);
        if (musicalKey != null)
            return musicalKey;

        // Try case-insensitive exact match
        musicalKey = await _context.MusicalKeys
            .FirstOrDefaultAsync(mk => mk.Name.ToLower() == keySignatureTrimmed.ToLower(), cancellationToken);
        if (musicalKey != null)
            return musicalKey;

        // Try normalized variations
        var normalizedKeyName = NormalizeKeySignature(keySignatureTrimmed);
        if (!string.IsNullOrEmpty(normalizedKeyName))
        {
            musicalKey = await GetByNameAsync(normalizedKeyName, cancellationToken);
            if (musicalKey != null)
                return musicalKey;
        }

        return null;
    }

    /// <summary>
    /// Normalizes various key signature formats to standard names
    /// Handles inputs like "c", "em", "f#", "cmajor", "aminor", etc.
    /// </summary>
    private static string NormalizeKeySignature(string keySignature)
    {
        var input = keySignature.ToLowerInvariant().Replace(" ", "").Replace("-", "");

        // Handle various formats
        return input switch
        {
            // Major keys - single letter
            "c" => "C Major",
            "g" => "G Major",
            "d" => "D Major",
            "a" => "A Major",
            "e" => "E Major",
            "b" => "B Major",
            "f#" or "fs" => "F# Major",
            "c#" or "cs" => "C# Major",
            "f" => "F Major",
            "bb" or "bf" => "Bb Major",
            "eb" or "ef" => "Eb Major",
            "ab" or "af" => "Ab Major",
            "db" or "df" => "Db Major",
            "gb" or "gf" => "Gb Major",

            // Major keys - explicit
            "cmajor" or "cmaj" => "C Major",
            "gmajor" or "gmaj" => "G Major",
            "dmajor" or "dmaj" => "D Major",
            "amajor" or "amaj" => "A Major",
            "emajor" or "emaj" => "E Major",
            "bmajor" or "bmaj" => "B Major",
            "f#major" or "f#maj" or "fsmajor" or "fsmaj" => "F# Major",
            "c#major" or "c#maj" or "csmajor" or "csmaj" => "C# Major",
            "fmajor" or "fmaj" => "F Major",
            "bbmajor" or "bbmaj" or "bfmajor" or "bfmaj" => "Bb Major",
            "ebmajor" or "ebmaj" or "efmajor" or "efmaj" => "Eb Major",
            "abmajor" or "abmaj" or "afmajor" or "afmaj" => "Ab Major",
            "dbmajor" or "dbmaj" or "dfmajor" or "dfmaj" => "Db Major",
            "gbmajor" or "gbmaj" or "gfmajor" or "gfmaj" => "Gb Major",

            // Minor keys - shorthand with 'm'
            "am" => "A Minor",
            "em" => "E Minor",
            "bm" => "B Minor",
            "f#m" or "fsm" => "F# Minor",
            "c#m" or "csm" => "C# Minor",
            "g#m" or "gsm" => "G# Minor",
            "d#m" or "dsm" => "D# Minor",
            "a#m" or "asm" => "A# Minor",
            "dm" => "D Minor",
            "gm" => "G Minor",
            "cm" => "C Minor",
            "fm" => "F Minor",
            "bbm" or "bfm" => "Bb Minor",
            "ebm" or "efm" => "Eb Minor",
            "abm" or "afm" => "Ab Minor",

            // Minor keys - explicit
            "aminor" or "amin" => "A Minor",
            "eminor" or "emin" => "E Minor",
            "bminor" or "bmin" => "B Minor",
            "f#minor" or "f#min" or "fsminor" or "fsmin" => "F# Minor",
            "c#minor" or "c#min" or "csminor" or "csmin" => "C# Minor",
            "g#minor" or "g#min" or "gsminor" or "gsmin" => "G# Minor",
            "d#minor" or "d#min" or "dsminor" or "dsmin" => "D# Minor",
            "a#minor" or "a#min" or "asminor" or "asmin" => "A# Minor",
            "dminor" or "dmin" => "D Minor",
            "gminor" or "gmin" => "G Minor",
            "cminor" or "cmin" => "C Minor",
            "fminor" or "fmin" => "F Minor",
            "bbminor" or "bbmin" or "bfminor" or "bfmin" => "Bb Minor",
            "ebminor" or "ebmin" or "efminor" or "efmin" => "Eb Minor",
            "abminor" or "abmin" or "afminor" or "afmin" => "Ab Minor",

            _ => string.Empty
        };
    }

    public Task<MusicalKey> UpdateAsync(Guid id, string keyLetter, string mode, int sharpsFlats, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<bool> IsMusicalKeyInUseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IEnumerable<MusicalKey>> GetByModeAsync(string mode, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}