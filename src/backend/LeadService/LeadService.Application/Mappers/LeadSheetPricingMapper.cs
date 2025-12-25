using LeadService.Application.DTOs;
using LeadService.Domain.Entities;

namespace LeadService.Application.Mappers;

public static class LeadSheetPricingMapper
{
    public static LeadSheetPricingDto ToDto(LeadSheetPricing pricing)
    {
        if (pricing == null)
            throw new ArgumentNullException(nameof(pricing));

        return new LeadSheetPricingDto
        {
            Id = pricing.Id,
            LeadSheetId = pricing.LeadSheetId,
            BasePrice = pricing.BasePrice,
            CurrentPrice = pricing.CurrentPrice,
            IsFree = pricing.IsFree,
            CurrencyId = pricing.CurrencyId,
            Currency = pricing.Currency != null ? CurrencyMapper.ToDto(pricing.Currency) : null,
            DiscountPercentage = pricing.DiscountPercentage,
            DiscountAmount = pricing.DiscountAmount,
            HasActiveDiscount = pricing.HasActiveDiscount,
            DiscountStartDate = pricing.DiscountStartDate,
            DiscountEndDate = pricing.DiscountEndDate,
            EffectiveFrom = pricing.EffectiveFrom,
            EffectiveUntil = pricing.EffectiveUntil,
            IsActive = pricing.IsActive,
            CreatedAt = pricing.CreatedAt,
            UpdatedAt = pricing.UpdatedAt
        };
    }

    public static LeadSheetPricing ToEntity(LeadSheetPricingDto dto, Currency currency)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));
        if (currency == null)
            throw new ArgumentNullException(nameof(currency));

        return LeadSheetPricing.Create(
            dto.LeadSheetId,
            dto.BasePrice,
            currency,
            dto.EffectiveFrom,
            dto.EffectiveUntil
        );
    }

    public static void UpdateEntity(LeadSheetPricing pricing, LeadSheetPricingDto dto, Currency? currency = null)
    {
        if (pricing == null)
            throw new ArgumentNullException(nameof(pricing));
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        // Update base price
        if (pricing.BasePrice != dto.BasePrice)
        {
            pricing.UpdateBasePrice(dto.BasePrice);
        }

        // Update discount if different
        if (pricing.DiscountPercentage != dto.DiscountPercentage ||
            pricing.DiscountStartDate != dto.DiscountStartDate ||
            pricing.DiscountEndDate != dto.DiscountEndDate)
        {
            if (dto.DiscountPercentage > 0)
            {
                pricing.SetDiscount(dto.DiscountPercentage, dto.DiscountStartDate, dto.DiscountEndDate);
            }
            else
            {
                pricing.ClearDiscount();
            }
        }

        // Update effective period
        if (pricing.EffectiveFrom != dto.EffectiveFrom ||
            pricing.EffectiveUntil != dto.EffectiveUntil)
        {
            pricing.UpdateEffectivePeriod(dto.EffectiveFrom, dto.EffectiveUntil);
        }

        // Update status
        if (pricing.IsActive != dto.IsActive)
        {
            if (dto.IsActive)
                pricing.Activate();
            else
                pricing.Deactivate();
        }
    }
}