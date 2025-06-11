//using Microsoft.AspNetCore.Identity;

//using UserService.Application.Dtos.Users;
//using UserService.Application.Services.Interfaces;
//using UserService.Domain.Entities;

//namespace UserService.Application.Services;

//public class UserService(UserManager<ApplicationUser> userManager) : IUserService
//{
//    private readonly UserManager<ApplicationUser> _userManager = userManager;

//    public async Task<UserResponse> RegisterAsync(RegisterRequest request)
//    {
//        var user = new ApplicationUser
//        {
//            UserName = request.Email,
//            Email = request.Email,
//            DisplayName = request.DisplayName,
//            FirstName = request.FirstName,
//            LastName = request.LastName,
//            IsEmailVerified = false,
//            CreatedAt = DateTime.UtcNow
//        };

//        var result = await _userManager.CreateAsync(user, request.Password);
//        if (!result.Succeeded)
//        {
//            throw new InvalidOperationException($"ApplicationUser creation failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
//        }

//        // Assign Member role
//        var roleResult = await _userManager.AddToRoleAsync(user, "Member");
//        if (!roleResult.Succeeded)
//        {
//            // Cleanup: Delete user if role assignment fails
//            await _userManager.DeleteAsync(user);
//            throw new InvalidOperationException($"Role assignment failed: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
//        }

//        return new UserResponse(
//            user.Id,
//            user.Email,
//            user.DisplayName,
//            user.FirstName,
//            user.LastName,
//            user.IsEmailVerified,
//            user.CreatedAt
//        );
//    }
//}