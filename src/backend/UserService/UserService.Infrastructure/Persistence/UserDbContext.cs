
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using OpenIddict.EntityFrameworkCore.Models;

using UserService.Domain.Entities;
using UserService.Domain.Enums;

namespace UserService.Infrastructure.Persistence
{
    public class UserDbContext(DbContextOptions<UserDbContext> options) :
        IdentityDbContext<ApplicationUser, ApplicationRole, Guid, IdentityUserClaim<Guid>, UserRole, IdentityUserLogin<Guid>, IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>(options)
    {
        public DbSet<UserProfile> UserProfiles { get; set; } = null!;
        public DbSet<Permission> Permissions { get; set; } = null!;
        public DbSet<RolePermission> RolePermissions { get; set; } = null!;
        public DbSet<UserPermissionAssignment> UserPermissionAssignments { get; set; } = null!;
        public DbSet<UserPreference> UserPreferences { get; set; } = null!;
        public DbSet<UserAddress> UserAddresses { get; set; } = null!;
        public DbSet<UserConsent> UserConsents { get; set; } = null!;
        public DbSet<AuditLogEntry> AuditLogEntries { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Explicitly configure OpenIddict entities with Guid keys
            builder.Entity<OpenIddictEntityFrameworkCoreApplication<Guid>>()
                .ToTable("OpenIddictApplications");

            builder.Entity<OpenIddictEntityFrameworkCoreAuthorization<Guid>>()
                .ToTable("OpenIddictAuthorizations");

            builder.Entity<OpenIddictEntityFrameworkCoreScope<Guid>>()
                .ToTable("OpenIddictScopes");

            builder.Entity<OpenIddictEntityFrameworkCoreToken<Guid>>()
                .ToTable("OpenIddictTokens");

            // Ignore default OpenIddict entities (string-based keys)
            builder.Ignore<OpenIddictEntityFrameworkCoreApplication>();
            builder.Ignore<OpenIddictEntityFrameworkCoreAuthorization>();
            builder.Ignore<OpenIddictEntityFrameworkCoreScope>();
            builder.Ignore<OpenIddictEntityFrameworkCoreToken>();

            builder.Entity<ApplicationUser>(b =>
            {
                b.ToTable("Users");
                b.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
                b.Property(u => u.LastName).HasMaxLength(100).IsRequired();
                b.Property(u => u.UserType).IsRequired()
                    .HasConversion<string>()
                    .HasMaxLength(50);
                b.Property(u => u.CreatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
                b.Property(u => u.DeactivationReason).HasMaxLength(500);

                b.Property(u => u.Status)
                    .HasConversion<string>();

                b.HasOne(u => u.Profile)
                 .WithOne(p => p.User)
                 .HasForeignKey<UserProfile>(p => p.UserId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<UserProfile>(b =>
            {
                b.ToTable("UserProfiles");
                b.HasKey(p => p.Id);

                b.HasIndex(p => p.UserId).IsUnique();

                b.Property(p => p.Bio).HasMaxLength(2000);
#pragma warning disable CS0618 // Type or member is obsolete
                b.Property(p => p.ProfilePictureUrl).HasMaxLength(2048);
#pragma warning restore CS0618 // Type or member is obsolete
                b.Property(p => p.CompanyName).HasMaxLength(255);
                b.Property(p => p.MusicalGenres).HasMaxLength(500);
                b.Property(p => p.Instruments).HasMaxLength(500);
                b.Property(p => p.Website).HasMaxLength(2048);

                b.Property(p => p.CreatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
                b.Property(p => p.UpdatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
            });

            builder.Entity<ApplicationRole>(b =>
            {
                b.ToTable("Roles");
                b.Property(r => r.Description).HasMaxLength(255);
                b.Property(r => r.CreatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
            });

            builder.Entity<UserRole>(b =>
            {
                b.ToTable("UserRoles");
                b.HasKey(ur => new { ur.UserId, ur.RoleId });

                b.HasOne(ur => ur.User)
                    .WithMany(u => u.UserRoles)
                    .HasForeignKey(ur => ur.UserId)
                    .IsRequired();

                b.HasOne(ur => ur.Role)
                    .WithMany(r => r.UserRoles)
                    .HasForeignKey(ur => ur.RoleId)
                    .IsRequired();

                b.HasOne(ur => ur.AssignedByUser)
                   .WithMany()
                   .HasForeignKey(ur => ur.AssignedByUserId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<IdentityUserClaim<Guid>>(b => b.ToTable("UserClaims"));
            builder.Entity<IdentityUserLogin<Guid>>(b => b.ToTable("UserLogins"));
            builder.Entity<IdentityRoleClaim<Guid>>(b => b.ToTable("RoleClaims"));
            builder.Entity<IdentityUserToken<Guid>>(b => b.ToTable("UserTokens"));

            builder.Entity<Permission>(b =>
            {
                b.ToTable("Permissions");
                b.HasKey(p => p.Id);
                b.Property(p => p.Name).IsRequired().HasMaxLength(150);
                b.HasIndex(p => p.Name).IsUnique();
                b.Property(p => p.Description).HasMaxLength(500);
                b.Property(p => p.Resource).IsRequired().HasMaxLength(100);
                b.Property(p => p.Action).IsRequired().HasMaxLength(100);
                b.Property(p => p.Category).HasMaxLength(100);
                b.Property(p => p.CreatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
            });

            builder.Entity<RolePermission>(b =>
            {
                b.ToTable("RolePermissions");
                b.HasKey(rp => new { rp.RoleId, rp.PermissionId });

                b.HasOne(rp => rp.Role)
                    .WithMany(r => r.RolePermissions)
                    .HasForeignKey(rp => rp.RoleId)
                    .IsRequired();

                b.HasOne(rp => rp.Permission)
                    .WithMany(p => p.RolePermissions)
                    .HasForeignKey(rp => rp.PermissionId)
                    .IsRequired();
            });

            builder.Entity<UserPermissionAssignment>(b =>
            {
                b.ToTable("UserPermissionAssignments");
                b.HasKey(upa => new { upa.UserId, upa.PermissionId });

                b.HasOne(upa => upa.User)
                    .WithMany(u => u.DirectPermissions)
                    .HasForeignKey(upa => upa.UserId)
                    .IsRequired();

                b.HasOne(upa => upa.Permission)
                    .WithMany(p => p.UserAssignments)
                    .HasForeignKey(upa => upa.PermissionId)
                    .IsRequired();

                b.HasOne(upa => upa.AssignedByUser)
                   .WithMany()
                   .HasForeignKey(upa => upa.AssignedByUserId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<UserPreference>(b =>
            {
                b.ToTable("UserPreferences");
                b.HasKey(up => up.Id);
                b.HasIndex(up => new { up.UserId, up.Key }).IsUnique();
                b.Property(up => up.Key).IsRequired().HasMaxLength(100);
                b.Property(up => up.Value).IsRequired().HasColumnType("jsonb");
                b.Property(up => up.LastUpdatedAt).IsRequired();

                b.HasOne(up => up.User)
                    .WithMany(u => u.Preferences)
                    .HasForeignKey(up => up.UserId)
                    .IsRequired();
            });

            builder.Entity<UserAddress>(b =>
            {
                b.ToTable("UserAddresses");
                b.HasKey(ua => ua.Id);
                b.Property(ua => ua.AddressLine1).IsRequired().HasMaxLength(255);
                b.Property(ua => ua.AddressLine2).HasMaxLength(255);
                b.Property(ua => ua.City).IsRequired().HasMaxLength(100);
                b.Property(ua => ua.StateOrProvince).IsRequired().HasMaxLength(100);
                b.Property(ua => ua.PostalCode).IsRequired().HasMaxLength(20);
                b.Property(ua => ua.CountryCode).IsRequired().HasMaxLength(2);
                b.Property(ua => ua.AddressType).IsRequired().HasConversion<string>().HasMaxLength(50);
                b.Property(ua => ua.ContactName).HasMaxLength(200);
                b.Property(ua => ua.ContactPhoneNumber).HasMaxLength(30);
                b.Property(ua => ua.CreatedAt).IsRequired().HasDefaultValueSql("timezone('utc', now())");
                b.Property(ua => ua.LastUpdatedAt).IsRequired();

                b.HasOne(ua => ua.User)
                    .WithMany(u => u.Addresses)
                    .HasForeignKey(ua => ua.UserId)
                    .IsRequired();
            });

            builder.Entity<UserConsent>(b =>
            {
                b.ToTable("UserConsents");
                b.HasKey(uc => uc.Id);
                b.HasIndex(uc => new { uc.UserId, uc.ConsentType, uc.Version }).IsUnique();
                b.Property(uc => uc.ConsentType).IsRequired().HasMaxLength(100);
                b.Property(uc => uc.Version).HasMaxLength(20);
                b.Property(uc => uc.GrantedByIpAddress).HasMaxLength(45);

                b.HasOne(uc => uc.User)
                    .WithMany(u => u.Consents)
                    .HasForeignKey(uc => uc.UserId)
                    .IsRequired();
            });

            builder.Entity<AuditLogEntry>(b =>
            {
                b.ToTable("AuditLogEntries");
                b.HasKey(al => al.Id);
                b.Property(al => al.ActionType).IsRequired().HasMaxLength(100);
                b.Property(al => al.EntityType).HasMaxLength(100);
                b.Property(al => al.EntityId).HasMaxLength(255);
                b.Property(al => al.Changes).HasColumnType("jsonb");
                b.Property(al => al.IpAddress).HasMaxLength(45);
                b.Property(al => al.UserAgent).HasMaxLength(500);
                b.Property(al => al.FailureReason).HasMaxLength(1000);

                b.HasOne(al => al.User)
                    .WithMany(u => u.AuthoredAuditLogEntries)
                    .HasForeignKey(al => al.UserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}