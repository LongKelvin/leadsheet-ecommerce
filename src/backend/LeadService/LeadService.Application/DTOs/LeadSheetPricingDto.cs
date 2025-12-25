namespace LeadService.Application.DTOs;

public class LeadSheetPricingDto
{
    public Guid Id { get; set; }
    public Guid LeadSheetId { get; set; }
    public decimal BasePrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsFree { get; set; }
    
    // Currency information
    public Guid CurrencyId { get; set; }
    public CurrencyDto? Currency { get; set; }
    
    // Discount information
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public bool HasActiveDiscount { get; set; }
    public DateTime? DiscountStartDate { get; set; }
    public DateTime? DiscountEndDate { get; set; }
    
    // Effective period
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveUntil { get; set; }
    public bool IsActive { get; set; }
    
    // Audit
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}