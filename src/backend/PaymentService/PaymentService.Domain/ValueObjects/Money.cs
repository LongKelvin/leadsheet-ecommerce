namespace PaymentService.Domain.ValueObjects;

/// <summary>
/// Value object representing a monetary amount with currency.
/// Immutable and validates business rules.
/// </summary>
public sealed record Money
{
    /// <summary>
    /// Amount in the smallest currency unit (cents for USD).
    /// </summary>
    public long AmountInCents { get; init; }

    /// <summary>
    /// ISO 4217 currency code (e.g., "USD", "EUR").
    /// </summary>
    public string Currency { get; init; }

    /// <summary>
    /// Amount in major currency units (dollars for USD).
    /// </summary>
    public decimal Amount => AmountInCents / 100m;

    private Money(long amountInCents, string currency)
    {
        if (amountInCents <= 0)
            throw new ArgumentException("Payment amount must be greater than zero. Free orders should not use Payment Service.", nameof(amountInCents));

        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency code is required.", nameof(currency));

        if (currency.Length != 3)
            throw new ArgumentException("Currency code must be a 3-letter ISO 4217 code.", nameof(currency));

        AmountInCents = amountInCents;
        Currency = currency.ToUpperInvariant();
    }

    public static Money FromCents(long amountInCents, string currency)
        => new(amountInCents, currency);

    public static Money FromAmount(decimal amount, string currency)
    {
        var amountInCents = (long)(amount * 100);
        return new Money(amountInCents, currency);
    }

    public override string ToString()
        => $"{Amount:F2} {Currency}";

    public bool Equals(Money? other)
    {
        if (other is null) return false;
        return AmountInCents == other.AmountInCents && 
               string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode()
        => HashCode.Combine(AmountInCents, Currency.ToUpperInvariant());
}
