using App.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace App.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Receptionist", "Dentist" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    logger.LogError("Could not create role {Role}: {Errors}", role, FormatErrors(roleResult.Errors));
                }
            }
        }

        await SeedUserAsync(
            userManager,
            logger,
            "Receptionist",
            "reception@clinic.test",
            "Clinic Receptionist",
            Environment.GetEnvironmentVariable("SEED_RECEPTIONIST_PASSWORD"));

        await SeedUserAsync(
            userManager,
            logger,
            "Dentist",
            "dentist@clinic.test",
            "Clinic Dentist",
            Environment.GetEnvironmentVariable("SEED_DENTIST_PASSWORD"));
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger,
        string role,
        string email,
        string fullName,
        string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Skipping seed user {Email}: the required environment variable for its password is missing.",
                email);
            return;
        }

        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IsActive = true,
                FullName = fullName
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                logger.LogError("Could not create seed user {Email}: {Errors}", email, FormatErrors(createResult.Errors));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                logger.LogError("Could not add {Email} to role {Role}: {Errors}", email, role, FormatErrors(roleResult.Errors));
            }
        }
    }

    private static string FormatErrors(IEnumerable<IdentityError> errors)
    {
        return string.Join("; ", errors.Select(error => error.Description));
    }
}
