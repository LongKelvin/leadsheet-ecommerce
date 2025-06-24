using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Infrastructure.Persistence;

namespace UserService.Infrastructure.Data
{
    public class DatabaseSeeder(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IConfiguration configuration,
        UserDbContext context,
        ILogger<DatabaseSeeder> logger)
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
        private readonly IConfiguration _configuration = configuration;
        private readonly UserDbContext _context = context;
        private readonly ILogger<DatabaseSeeder> _logger = logger;

        public async Task SeedAsync()
        {
            _logger.LogInformation("Starting database seeding...");

            await SeedRolesAsync();
            await SeedAdminUserAsync();
            await SeedTestUserAsync();
            // await SeedOpenIddictClientsAndScopesAsync();

            _logger.LogInformation("Database seeding completed.");
        }

        private async Task SeedRolesAsync()
        {
            _logger.LogInformation("Seeding roles...");
            var roles = new[]
            {
                // For Lead-sheet E commerce:
                new { Name = UserRoleName.Customer, Description = "Default role for customers.", IsSystem = false, UserTypeAssociation = UserType.Member },
                new { Name = UserRoleName.Composer, Description = "Role for users who upload and manage lead-sheets.", IsSystem = false, UserTypeAssociation = UserType.Composer },
                new { Name = UserRoleName.Moderator, Description = "Role for content moderation.", IsSystem = false, UserTypeAssociation = UserType.InternalStaff },
                new { Name = UserRoleName.Admin, Description = "Administrative role with full access.", IsSystem = true, UserTypeAssociation = UserType.Admin } // Admin is a system role
            };

            foreach (var roleInfo in roles)
            {
                if (!await _roleManager.RoleExistsAsync(roleInfo.Name))
                {
                    var roleEntity = new ApplicationRole
                    {
                        Name = roleInfo.Name,
                        NormalizedName = roleInfo.Name.ToUpperInvariant(), // Important for RoleManager
                        Description = roleInfo.Description,
                        IsActive = true,
                        IsSystemRole = roleInfo.IsSystem,
                        CreatedAt = DateTime.UtcNow
                    };
                    var result = await _roleManager.CreateAsync(roleEntity);
                    if (!result.Succeeded)
                    {
                        var errorMsg = $"Failed to create role {roleInfo.Name}: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                        _logger.LogError(errorMsg);
                        throw new InvalidOperationException(errorMsg);
                    }
                    _logger.LogInformation("Role '{RoleName}' created.", roleInfo.Name);
                }
                else
                {
                    _logger.LogInformation("Role '{RoleName}' already exists.", roleInfo.Name);
                }
            }
        }

        private async Task SeedAdminUserAsync()
        {
            _logger.LogInformation("Seeding admin user...");
            var adminEmail = _configuration["SeedData:AdminUser:Email"] ?? "admin@leadsheet.com";
            var adminPassword = _configuration["SeedData:AdminUser:Password"] ?? "AdminP@ssw0rd!";
            var adminFirstName = _configuration["SeedData:AdminUser:FirstName"] ?? "Admin";
            var adminLastName = _configuration["SeedData:AdminUser:LastName"] ?? "User";

            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = adminFirstName,
                    LastName = adminLastName,
                    EmailConfirmed = true,
                    Status = UserStatus.Active,
                    UserType = UserType.Admin, // Set UserType
                    CreatedAt = DateTime.UtcNow,
                    SecurityStamp = Guid.NewGuid().ToString() // Important for Identity
                };

                var result = await _userManager.CreateAsync(adminUser, adminPassword);
                if (!result.Succeeded)
                {
                    var errorMsg = $"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                    _logger.LogError(errorMsg);
                    throw new InvalidOperationException(errorMsg);
                }
                _logger.LogInformation("Admin user '{AdminEmail}' created with ID '{AdminUserId}'.", adminEmail, adminUser.Id);

                // Seed UserProfile for Admin
                var adminProfile = new UserProfile
                {
                    UserId = adminUser.Id,
                    User = adminUser,
                    Bio = "System Administrator",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.UserProfiles.Add(adminProfile);

                result = await _userManager.AddToRoleAsync(adminUser, UserRoleName.Admin);
                if (!result.Succeeded)
                {
                    // Attempt to clean up if role assignment fails
                    await _userManager.DeleteAsync(adminUser);
                    var errorMsg = $"Failed to assign Admin role to admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                    _logger.LogError(errorMsg);
                    throw new InvalidOperationException(errorMsg);
                }
                _logger.LogInformation("Role '{AdminRole}' assigned to admin user '{AdminEmail}'.", UserRoleName.Admin, adminEmail);
            }
            else
            {
                _logger.LogInformation("Admin user '{AdminEmail}' already exists.", adminEmail);
                // Ensure admin user has Admin role even if they exist
                if (!await _userManager.IsInRoleAsync(adminUser, UserRoleName.Admin))
                {
                    var result = await _userManager.AddToRoleAsync(adminUser, UserRoleName.Admin);
                    if (!result.Succeeded)
                    {
                        _logger.LogWarning("Failed to assign Admin role to existing admin user {AdminEmail}: {Errors}", adminEmail, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                    else
                    {
                        _logger.LogInformation("Role '{AdminRole}' assigned to existing admin user '{AdminEmail}'.", UserRoleName.Admin, adminEmail);
                    }
                }
            }
        }

        private async Task SeedTestUserAsync()
        {
            _logger.LogInformation("Seeding test user (Customer)...");
            var testEmail = _configuration["SeedData:TestUser:Email"] ?? "customer@leadsheet.com";
            var testPassword = _configuration["SeedData:TestUser:Password"] ?? "CustP@ssw0rd!";
            var testFirstName = _configuration["SeedData:TestUser:FirstName"] ?? "Test";
            var testLastName = _configuration["SeedData:TestUser:LastName"] ?? "Customer";

            var testUser = await _userManager.FindByEmailAsync(testEmail);
            if (testUser == null)
            {
                testUser = new ApplicationUser
                {
                    UserName = testEmail,
                    Email = testEmail,
                    FirstName = testFirstName,
                    LastName = testLastName,
                    EmailConfirmed = true,
                    Status = UserStatus.Active,
                    UserType = UserType.Member,
                    CreatedAt = DateTime.UtcNow,
                    SecurityStamp = Guid.NewGuid().ToString()
                };

                var result = await _userManager.CreateAsync(testUser, testPassword);
                if (!result.Succeeded)
                {
                    var errorMsg = $"Failed to create test user: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                    _logger.LogError(errorMsg);
                    throw new InvalidOperationException(errorMsg);
                }
                _logger.LogInformation("Test user '{TestEmail}' created with ID '{TestUserId}'.", testEmail, testUser.Id);

                // Seed UserProfile for Test User
                var testProfile = new UserProfile
                {
                    UserId = testUser.Id,
                    User = testUser,
                    Bio = "A regular test customer.",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.UserProfiles.Add(testProfile);

                result = await _userManager.AddToRoleAsync(testUser, UserRoleName.Customer);
                if (!result.Succeeded)
                {
                    await _userManager.DeleteAsync(testUser);
                    var errorMsg = $"Failed to assign Customer role to test user: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                    _logger.LogError(errorMsg);
                    throw new InvalidOperationException(errorMsg);
                }
                _logger.LogInformation("Role '{CustomerRole}' assigned to test user '{TestEmail}'.", UserRoleName.Customer, testEmail);
            }
            else
            {
                _logger.LogInformation("Test user '{TestEmail}' already exists.", testEmail);
                if (!await _userManager.IsInRoleAsync(testUser, UserRoleName.Customer))
                {
                    var result = await _userManager.AddToRoleAsync(testUser, UserRoleName.Customer);
                    if (!result.Succeeded)
                    {
                        _logger.LogWarning("Failed to assign Customer role to existing test user {TestEmail}: {Errors}", testEmail, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                    else
                    {
                        _logger.LogInformation("Role '{CustomerRole}' assigned to existing test user '{TestEmail}'.", UserRoleName.Customer, testEmail);
                    }
                }
            }
        }
    }

    // Define role names as constants for consistency
    public static class UserRoleName
    {
        public const string Admin = "Admin";
        public const string Customer = "Customer";
        public const string Composer = "Composer";
        public const string Moderator = "Moderator";
        public const string Member = "Member";
    }
}