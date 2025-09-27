namespace LeadService.Domain.Exceptions;

public class LeadSheetNotFoundException : DomainException
{
    public LeadSheetNotFoundException(Guid leadSheetId) 
        : base($"LeadSheet with ID '{leadSheetId}' was not found.") { }

    public LeadSheetNotFoundException(string message) : base(message) { }
}