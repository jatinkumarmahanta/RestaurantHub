
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace RestaurantHub.Infrastructure.Identity;

public static class DevelopmentManagerSeeder
{
    public static async Task SeedAsync(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        var fullName = configuration["DevelopmentManager:FullName"];
        var email = configuration["DevelopmentManager:Email"];
        var password = configuration["DevelopmentManager:Password"];

        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Development Manager credentials are not configured.");
        }

        // Ensure the Manager role exists.
        if (!await roleManager.RoleExistsAsync("Manager"))
        {
            throw new InvalidOperationException(
                "Manager role does not exist. Seed roles first.");
        }

        var user = await userManager.FindByEmailAsync(email);

        if (user != null)
        {
            // Never silently promote an existing customer.
            if (!await userManager.IsInRoleAsync(user, "Manager"))
            {
                throw new InvalidOperationException(
                    "The configured development account already exists " +
                    "but is not a Manager. Use a different email.");
            }

            return;
        }

        user = new ApplicationUser
        {
            FullName = fullName,
            Email = email,
            UserName = email,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            user,
            password);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(
                ", ",
                createResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Development Manager creation failed: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(
            user,
            "Manager");

        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);

            var errors = string.Join(
                ", ",
                roleResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Development Manager role assignment failed: {errors}");
        }
    }
}
