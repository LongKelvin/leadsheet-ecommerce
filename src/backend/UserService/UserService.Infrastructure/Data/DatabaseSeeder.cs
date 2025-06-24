using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

using UserService.Domain.Entities;
using UserService.Domain.Enums;

namespace UserService.Infrastructure.Data;

public class DatabaseSeeder(UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager, IConfiguration configuration)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
    private readonly IConfiguration _configuration = configuration;

    public async Task SeedAsync()
    {
        // Seed roles
        var roles = new[]
        {
            new { Name = "Member", Description = "Basic user role" },
            new { Name = "PremiumMember", Description = "Premium user role with extra features" },
            new { Name = "Seller", Description = "ApplicationUser role for selling products" },
            new { Name = "Admin", Description = "Administrative role with full access" },
            new { Name = "Artist", Description = "ApplicationUser role for content creators" }
        };

        foreach (var role in roles)
        {
            if (!await _roleManager.RoleExistsAsync(role.Name))
            {
                var roleEntity = new ApplicationRole { Name = role.Name, Description = role.Description };
                var result = await _roleManager.CreateAsync(roleEntity);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to create role {role.Name}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }
        }

        // Seed admin user
        var adminEmail = _configuration["Seed:AdminEmail"] ?? "admin@gmail.com";
        var adminPassword = _configuration["Seed:AdminPassword"] ?? "admin@123";
        var adminUser = await _userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                DisplayName = "Administrator",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(adminUser, adminPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            result = await _userManager.AddToRoleAsync(adminUser, "Admin");
            if (!result.Succeeded)
            {
                await _userManager.DeleteAsync(adminUser);
                throw new InvalidOperationException($"Failed to assign Admin role: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        // Seed test user
        var testEmail = _configuration["Seed:TestEmail"] ?? "test@gmail.com";
        var testPassword = _configuration["Seed:TestPassword"] ?? "test@123!";
        var testUser = await _userManager.FindByEmailAsync(testEmail);
        if (testUser == null)
        {
            testUser = new ApplicationUser
            {
                UserName = testEmail,
                Email = testEmail,
                DisplayName = "Test ApplicationUser",
                FirstName = "Test",
                LastName = "ApplicationUser",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(testUser, testPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to create test user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            result = await _userManager.AddToRoleAsync(testUser, "Member");
            if (!result.Succeeded)
            {
                await _userManager.DeleteAsync(testUser);
                throw new InvalidOperationException($"Failed to assign Member role: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
    }
}