using Microsoft.AspNetCore.Identity;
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
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if ((await users.GetUsersInRoleAsync("PlatformAdmin")).Count > 0)
        {
            Console.WriteLine("A platform admin already exists.");
            return;
        }
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("Enter a valid admin email.");
        var db = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var admin = new ApplicationUser { FullName = "Platform Admin", UserName = email,
            Email = email, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        var result = await users.CreateAsync(admin, password);
        if (result.Succeeded) result = await users.AddToRoleAsync(admin, "PlatformAdmin");
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        await transaction.CommitAsync();
        Console.WriteLine("Platform admin created.");
    }
}
