using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Identity;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.API.Controllers;

[ApiController]
public class StaffController(RestaurantDbContext db, IServiceScopeFactory scopes) : ControllerBase
{
    public record Onboarding(CreateRestaurantRequest Restaurant, RegisterRequest Manager);
    public record Assignment([Required] string ChefId);
    private string ManagerId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [Authorize(Roles = "PlatformAdmin")]
    [HttpPost("api/admin/restaurants")]
    public async Task<IActionResult> Onboard(Onboarding request)
    {
        if (string.IsNullOrWhiteSpace(request.Restaurant.Name) ||
            string.IsNullOrWhiteSpace(request.Restaurant.Address))
            return BadRequest(new { message = "Enter the restaurant name and address." });

        return await CreateWithAccount(request.Manager, "Manager", null,
            async (services, manager) =>
            {
                var restaurants = services.GetRequiredService<IRestaurantService>();
                return Ok(await restaurants.CreateAsync(request.Restaurant, manager.Id));
            });
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("api/manager/restaurants/{id:int}/chefs")]
    public async Task<IActionResult> AddChef(int id, RegisterRequest request)
    {
        var managerId = ManagerId;
        return await CreateWithAccount(request, "Chef", id,
            async (services, chef) =>
            {
                var chefs = services.GetRequiredService<IChefAssignmentService>();
                var assignment = await chefs.AssignChefAsync(id, managerId, chef.Id);
                if (assignment == null) return NotFound();
                return Ok(assignment);
            });
    }

    private async Task<IActionResult> CreateWithAccount(RegisterRequest request, string role,
        int? restaurantId, Func<IServiceProvider, ApplicationUser, Task<IActionResult>> finish)
    {
        var requestToken = HttpContext.RequestAborted;
        string? pendingId = null;
        IActionResult? pendingResponse = null;
        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async cancellationToken =>
        {
            // All Identity and business services share this attempt's scoped context.
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var attempt = services.GetRequiredService<RestaurantDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();

            // A lost commit acknowledgement can leave a successful transaction.
            // Check the exact new account, never infer success from email alone.
            if (pendingId != null && pendingResponse != null &&
                await attempt.Users.AsNoTracking().AnyAsync(u => u.Id == pendingId, cancellationToken))
                return pendingResponse;

            await using var transaction = await attempt.Database.BeginTransactionAsync(cancellationToken);
            if (restaurantId is int id &&
                !await attempt.Restaurants.AnyAsync(r => r.Id == id && r.ManagerId == ManagerId, cancellationToken))
                return NotFound();

            var user = new ApplicationUser
            {
                FullName = request.FullName.Trim(),
                UserName = request.Email, Email = request.Email,
                IsActive = true, CreatedAtUtc = DateTime.UtcNow
            };
            var result = await users.CreateAsync(user, request.Password);
            if (result.Succeeded) result = await users.AddToRoleAsync(user, role);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("account", error.Description);
                return ValidationProblem(ModelState);
            }

            var response = await finish(services, user);
            if (response is not OkObjectResult) return response;
            pendingId = user.Id;
            pendingResponse = response;
            await transaction.CommitAsync(cancellationToken);
            return response;
        }, requestToken);
    }

    [Authorize(Roles = "Manager")]
    [HttpPatch("api/manager/orders/{id:int}/chef")]
    public async Task<IActionResult> Assign(int id, Assignment request)
    {
        var changed = await db.Orders.Where(o => o.Id == id && o.Restaurant.ManagerId == ManagerId &&
            (o.Status == OrderStatus.Accepted || (o.Status == OrderStatus.Preparing && o.AssignedChefId == null)) &&
            o.Restaurant.Chefs.Any(c => c.ChefId == request.ChefId) &&
            db.Users.Any(u => u.Id == request.ChefId && u.IsActive))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.AssignedChefId, request.ChefId));
        if (changed == 0)
            return Conflict(new { message = "Choose an active chef at this restaurant before cooking starts." });
        return NoContent();
    }
}
