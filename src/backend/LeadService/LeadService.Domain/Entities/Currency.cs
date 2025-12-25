using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Currency master data entity with ISO 4217 codes and VND support
/// Provides currency information, validation, and formatting capabilities
/// </summary>
public class Currency
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty; // ISO 4217 code (USD, EUR, VND)
    public string Name { get; private set; } = string.Empty; // Full name (US Dollar, Euro, Vietnamese Dong)
    public string Symbol { get; private set; } = string.Empty; // Currency symbol ($, €, ₫)
    public int DecimalPlaces { get; private set; } // Number of decimal places (2 for USD, 0 for VND)
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Domain events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected Currency() { } // EF Core constructor

    private Currency(string code, string name, string symbol, int decimalPlaces)
    {
        Id = Guid.NewGuid();
        Code = code;
        Name = name;
        Symbol = symbol;
        DecimalPlaces = decimalPlaces;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Creates a new currency with validation
    /// </summary>
    public static Currency Create(string code, string name, string symbol, int decimalPlaces)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 3)
            throw new ArgumentException("Currency code must be exactly 3 characters", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Currency name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Currency symbol is required", nameof(symbol));

        if (decimalPlaces < 0 || decimalPlaces > 4)
            throw new ArgumentException("Decimal places must be between 0 and 4", nameof(decimalPlaces));

        return new Currency(code.ToUpperInvariant(), name, symbol, decimalPlaces);
    }

    /// <summary>
    /// Predefined factory method for US Dollar
    /// </summary>
    public static Currency USD() => new("USD", "US Dollar", "$", 2);

    /// <summary>
    /// Predefined factory method for Euro
    /// </summary>
    public static Currency EUR() => new("EUR", "Euro", "€", 2);

    /// <summary>
    /// Predefined factory method for British Pound
    /// </summary>
    public static Currency GBP() => new("GBP", "British Pound Sterling", "£", 2);

    /// <summary>
    /// Predefined factory method for Canadian Dollar
    /// </summary>
    public static Currency CAD() => new("CAD", "Canadian Dollar", "C$", 2);

    /// <summary>
    /// Predefined factory method for Australian Dollar
    /// </summary>
    public static Currency AUD() => new("AUD", "Australian Dollar", "A$", 2);

    /// <summary>
    /// Predefined factory method for Vietnamese Dong
    /// </summary>
    public static Currency VND() => new("VND", "Vietnamese Dong", "₫", 0);

    /// <summary>
    /// Formats an amount according to currency rules
    /// </summary>
    public string FormatAmount(decimal amount)
    {
        var roundedAmount = Math.Round(amount, DecimalPlaces);
        
        return DecimalPlaces switch
        {
            0 => $"{Symbol}{roundedAmount:F0}",
            1 => $"{Symbol}{roundedAmount:F1}",
            2 => $"{Symbol}{roundedAmount:F2}",
            3 => $"{Symbol}{roundedAmount:F3}",
            4 => $"{Symbol}{roundedAmount:F4}",
            _ => $"{Symbol}{roundedAmount:F2}"
        };
    }

    /// <summary>
    /// Updates currency properties
    /// </summary>
    public void Update(string name, string symbol, int decimalPlaces, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Currency name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Currency symbol is required", nameof(symbol));

        if (decimalPlaces < 0 || decimalPlaces > 4)
            throw new ArgumentException("Decimal places must be between 0 and 4", nameof(decimalPlaces));

        Name = name;
        Symbol = symbol;
        DecimalPlaces = decimalPlaces;
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Activates the currency
    /// </summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Deactivates the currency
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the currency symbol
    /// </summary>
    public void UpdateSymbol(string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            throw new DomainException("Symbol cannot be null or empty");

        Symbol = symbol.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the currency name
    /// </summary>
    public void UpdateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name cannot be null or empty");

        Name = name.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates the decimal places
    /// </summary>
    public void UpdateDecimalPlaces(int decimalPlaces)
    {
        if (decimalPlaces < 0 || decimalPlaces > 4)
            throw new DomainException("Decimal places must be between 0 and 4");

        DecimalPlaces = decimalPlaces;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }
}