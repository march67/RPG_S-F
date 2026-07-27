namespace BackBase.Infrastructure.Authentication;

using BackBase.Application.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public static class AdminSeedingExtensions
{
    private const string LoggerCategory = "AdminSeeding";

    public static async Task SeedAdminAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AdminSeedSettings>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(LoggerCategory);

        var settings = options.Value;

        var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin).ConfigureAwait(false);
        var superAdmins = await userManager.GetUsersInRoleAsync(AppRoles.SuperAdmin).ConfigureAwait(false);
        if (admins.Count > 0 || superAdmins.Count > 0)
        {
            logger.LogInformation("A privileged (Admin or SuperAdmin) user already exists, skipping admin seeding.");
            return;
        }

        if (string.IsNullOrWhiteSpace(settings.Email) || string.IsNullOrWhiteSpace(settings.Password))
        {
            throw new InvalidOperationException(
                "No admin user exists and AdminSeed configuration is missing or empty. Set AdminSeed:Email and AdminSeed:Password (e.g. via .env / User Secrets).");
        }

        var existing = await userManager.FindByEmailAsync(settings.Email).ConfigureAwait(false);
        if (existing is not null)
        {
            logger.LogInformation("Seed email already exists, promoting to Admin.");
            var promote = await userManager.AddToRoleAsync(existing, AppRoles.Admin).ConfigureAwait(false);
            if (!promote.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to promote existing user to admin: {Describe(promote)}");
            }

            return;
        }

        var user = new ApplicationUser { UserName = settings.Email, Email = settings.Email, EmailConfirmed = true };
        var createResult = await userManager.CreateAsync(user, settings.Password).ConfigureAwait(false);

        if (!createResult.Succeeded &&
            createResult.Errors.Any(e => e.Code is IdentityErrorCodes.DuplicateEmail or IdentityErrorCodes.DuplicateUserName))
        {
            logger.LogInformation("Admin created concurrently by another instance, skipping admin seeding.");
            return;
        }

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to create seeded admin user: {Describe(createResult)}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Admin).ConfigureAwait(false);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to assign Admin role to seeded user: {Describe(roleResult)}");
        }

        logger.LogInformation("Admin user seeded successfully.");
    }

    private static string Describe(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(e => e.Description));
}
