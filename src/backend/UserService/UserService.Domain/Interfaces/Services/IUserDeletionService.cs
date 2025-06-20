namespace UserService.Domain.Interfaces.Services
{
    public interface IUserDeletionService
    {
        Task<bool> SoftDeleteUserAsync(Guid userId, string reason, Guid? deletedByUserId);

        Task<bool> AnonymizeUserAsync(Guid userId, Guid? anonymizedByUserId);

        Task<bool> HardDeleteUserAsync(Guid userId, Guid? deletedByUserId); // Use with extreme caution
    }
}