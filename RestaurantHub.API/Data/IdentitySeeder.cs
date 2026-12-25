using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantHub.Infrastructure.Identity;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.API.Data;

public static class IdentitySeeder
{
    public static async Task SeedAdminAsync(IServiceProvider services, IConfiguration config)
    {
        var email = config["BootstrapAdmin:Email"];
        var password = config["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return;

        await using var owner = services.CreateAsyncScope();
        var strategy = owner.ServiceProvider.GetRequiredService<RestaurantDbContext>()
            .Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            if ((await users.GetUsersInRoleAsync("PlatformAdmin")).Count > 0)
            {
                await transaction.CommitAsync();
                Console.WriteLine("A platform admin already exists.");
                return;
            }
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
                throw new ArgumentException("Enter a valid admin email.");

            var admin = new ApplicationUser
            {
                FullName = "Platform Admin", UserName = email, Email = email,
                IsActive = true, CreatedAtUtc = DateTime.UtcNow
            };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) result = await users.AddToRoleAsync(admin, "PlatformAdmin");
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
            await transaction.CommitAsync();
            Console.WriteLine("Platform admin created.");
        });
    }
}
