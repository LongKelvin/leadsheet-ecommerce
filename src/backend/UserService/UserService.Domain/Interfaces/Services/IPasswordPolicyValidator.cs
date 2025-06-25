// Ignore Spelling: Validator

using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Services
{
    public interface IPasswordPolicyValidator
    {
        Task<(bool IsValid, IEnumerable<string> Errors)> ValidatePasswordAsync(ApplicationUser? user, string password);
    }
}