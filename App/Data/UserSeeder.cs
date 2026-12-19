using App.Models;
using App.Models.Entities;
using App.Services;
using Microsoft.EntityFrameworkCore;

namespace App.Data;

// Creates the demo accounts on startup if they do not exist yet.
// Passwords come from the .env file and are stored only as hashes.
public static class UserSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("UserSeeder");
        var db = services.GetRequiredService<ApplicationDbContext>();

        await SeedUserAsync(db, logger, "admin@clinic.test", "Clinic Admin",
            RoleNames.Admin, Environment.GetEnvironmentVariable("SEED_ADMIN_PASSWORD"));

        await SeedUserAsync(db, logger, "reception@clinic.test", "Clinic Receptionist",
            RoleNames.Receptionist, Environment.GetEnvironmentVariable("SEED_RECEPTIONIST_PASSWORD"));

        await SeedUserAsync(db, logger, "dentist@clinic.test", "Clinic Dentist",
            RoleNames.Doctor, Environment.GetEnvironmentVariable("SEED_DENTIST_PASSWORD"));
    }

    private static async Task SeedUserAsync(
        ApplicationDbContext db, ILogger logger,
        string email, string fullName, string roleName, string? password)
    {
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            return; // never overwrite an existing user or their password
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < PasswordPolicy.MinLength)
        {
            logger.LogWarning(
                "Skipping seed user {Email}: its password environment variable is missing or shorter than 8 characters.",
                email);
            return;
        }

        // Look the role up by name instead of hard-coding its number.
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Name == roleName);
        if (role is null)
        {
            logger.LogError("Skipping seed user {Email}: role {Role} does not exist. Was the migration applied?", email, roleName);
            return;
        }

        db.Users.Add(new ApplicationUser
        {
            Email = email,
            FullName = fullName,
            PasswordHash = PasswordHasher.Hash(password),
            IsActive = true,
            RoleId = role.RoleId
        });

        await db.SaveChangesAsync();
    }
}
