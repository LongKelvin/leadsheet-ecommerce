using LeadService.Application.DTOs;
using LeadService.Domain.Entities;

namespace LeadService.Application.Mappers;

public static class CurrencyMapper
{
    public static CurrencyDto ToDto(Currency currency)
    {
        return new CurrencyDto
        {
            Id = currency.Id,
            Code = currency.Code,
            Symbol = currency.Symbol,
            Name = currency.Name,
            DecimalPlaces = currency.DecimalPlaces,
            IsActive = currency.IsActive,
            CreatedAt = currency.CreatedAt,
            UpdatedAt = currency.UpdatedAt
        };
    }

    public static Currency ToEntity(CurrencyDto dto)
    {
        // Note: This is typically used for updating existing entities
        // For creating new currencies, use Currency.Create() factory method
        return Currency.Create(dto.Code, dto.Symbol, dto.Name, dto.DecimalPlaces);
    }

    public static void UpdateEntity(Currency currency, CurrencyDto dto)
    {
        // Update properties that can be changed
        // Note: Code should generally not be changed as it affects relationships
        if (currency.Symbol != dto.Symbol)
            currency.UpdateSymbol(dto.Symbol);
        
        if (currency.Name != dto.Name)
            currency.UpdateName(dto.Name);
        
        if (currency.DecimalPlaces != dto.DecimalPlaces)
            currency.UpdateDecimalPlaces(dto.DecimalPlaces);
        
        if (currency.IsActive != dto.IsActive)
        {
            if (dto.IsActive)
                currency.Activate();
            else
                currency.Deactivate();
        }
    }
}