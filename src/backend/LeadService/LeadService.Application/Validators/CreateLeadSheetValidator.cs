using FluentValidation;
using LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheet;

namespace LeadService.Application.Validators;

public class CreateLeadSheetValidator : AbstractValidator<CreateLeadSheetCommand>
{
    public CreateLeadSheetValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title cannot exceed 200 characters");

        RuleFor(x => x.Composer)
            .NotEmpty()
            .WithMessage("Composer is required")
            .MaximumLength(100)
            .WithMessage("Composer cannot exceed 100 characters");

        RuleFor(x => x.Arranger)
            .MaximumLength(100)
            .WithMessage("Arranger cannot exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Arranger));

        RuleFor(x => x.Lyricist)
            .MaximumLength(100)
            .WithMessage("Lyricist cannot exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Lyricist));

        RuleFor(x => x.Genre)
            .IsInEnum()
            .WithMessage("Invalid genre selected");

        RuleFor(x => x.KeySignature)
            .NotEmpty()
            .WithMessage("Key signature is required")
            .Must(BeValidKeySignature)
            .WithMessage("Invalid key signature");

        RuleFor(x => x.Difficulty)
            .IsInEnum()
            .WithMessage("Invalid difficulty level selected");

        RuleFor(x => x.Tempo)
            .GreaterThan(0)
            .WithMessage("Tempo must be greater than zero")
            .LessThanOrEqualTo(300)
            .WithMessage("Tempo cannot exceed 300 BPM")
            .When(x => x.Tempo.HasValue);

        RuleFor(x => x.DurationSeconds)
            .GreaterThan(0)
            .WithMessage("Duration must be greater than zero")
            .LessThanOrEqualTo(7200) // 2 hours max
            .WithMessage("Duration cannot exceed 2 hours")
            .When(x => x.DurationSeconds.HasValue);

        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .WithMessage("Description cannot exceed 2000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.ChordProgression)
            .MaximumLength(1000)
            .WithMessage("Chord progression cannot exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.ChordProgression));

        RuleFor(x => x.Form)
            .MaximumLength(100)
            .WithMessage("Form cannot exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Form));

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Price cannot be negative")
            .LessThanOrEqualTo(9999.99m)
            .WithMessage("Price cannot exceed $9,999.99");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .WithMessage("Currency is required")
            .Length(3)
            .WithMessage("Currency must be 3 characters long")
            .Must(BeValidCurrency)
            .WithMessage("Invalid currency code");

        RuleFor(x => x.LicenseType)
            .IsInEnum()
            .WithMessage("Invalid license type selected");

        RuleFor(x => x.CreatedBy)
            .NotEmpty()
            .WithMessage("CreatedBy is required");
    }

    private static bool BeValidKeySignature(string keySignature)
    {
        var validKeys = new[]
        {
            "C", "C#", "Db", "D", "D#", "Eb", "E", "F", "F#", "Gb", "G", "G#", "Ab", "A", "A#", "Bb", "B",
            "C Major", "C# Major", "Db Major", "D Major", "D# Major", "Eb Major", "E Major", "F Major", 
            "F# Major", "Gb Major", "G Major", "G# Major", "Ab Major", "A Major", "A# Major", "Bb Major", "B Major",
            "C Minor", "C# Minor", "Db Minor", "D Minor", "D# Minor", "Eb Minor", "E Minor", "F Minor",
            "F# Minor", "Gb Minor", "G Minor", "G# Minor", "Ab Minor", "A Minor", "A# Minor", "Bb Minor", "B Minor",
            "Cm", "C#m", "Dbm", "Dm", "D#m", "Ebm", "Em", "Fm", "F#m", "Gbm", "Gm", "G#m", "Abm", "Am", "A#m", "Bbm", "Bm"
        };

        return validKeys.Contains(keySignature, StringComparer.OrdinalIgnoreCase);
    }

    private static bool BeValidCurrency(string currency)
    {
        var validCurrencies = new[] { "USD", "EUR", "GBP", "CAD", "AUD", "JPY" };
        return validCurrencies.Contains(currency.ToUpper());
    }
}