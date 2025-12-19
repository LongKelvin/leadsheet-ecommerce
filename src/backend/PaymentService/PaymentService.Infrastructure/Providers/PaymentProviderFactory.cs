using PaymentService.Application.Interfaces;
using PaymentService.Domain.Enums;

namespace PaymentService.Infrastructure.Providers;

/// <summary>
/// Factory for resolving payment providers.
/// Enables provider-agnostic code in application layer.
/// </summary>
public sealed class PaymentProviderFactory : IPaymentProviderFactory
{
    private readonly IEnumerable<IPaymentProvider> _providers;

    public PaymentProviderFactory(IEnumerable<IPaymentProvider> providers)
    {
        _providers = providers;
    }

    public IPaymentProvider GetProvider(PaymentProvider provider)
    {
        var implementation = _providers.FirstOrDefault(p => p.ProviderType == provider);

        if (implementation is null)
            throw new NotSupportedException($"Payment provider {provider} is not configured.");

        return implementation;
    }

    public IPaymentProvider GetProvider(string providerName)
    {
        if (!Enum.TryParse<PaymentProvider>(providerName, ignoreCase: true, out var provider))
            throw new ArgumentException($"Invalid provider name: {providerName}", nameof(providerName));

        return GetProvider(provider);
    }
}
