using PaymentService.Domain.Enums;

namespace PaymentService.Application.Interfaces;

/// <summary>
/// Factory for resolving payment providers by type.
/// Enables clean provider selection without hard-coding.
/// </summary>
public interface IPaymentProviderFactory
{
    /// <summary>
    /// Gets the payment provider implementation for the specified provider type.
    /// </summary>
    IPaymentProvider GetProvider(PaymentProvider provider);

    /// <summary>
    /// Gets the payment provider implementation for the specified provider name.
    /// Used for webhook routing.
    /// </summary>
    IPaymentProvider GetProvider(string providerName);
}
