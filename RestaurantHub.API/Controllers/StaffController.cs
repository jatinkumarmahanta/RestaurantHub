using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Identity;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.API.Controllers;

[ApiController]
public class StaffController(RestaurantDbContext db, UserManager<ApplicationUser> users,
    IRestaurantService restaurants, IChefAssignmentService chefs) : ControllerBase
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
        await using var transaction = await db.Database.BeginTransactionAsync();
        var manager = await CreateStaff(request.Manager, "Manager");
        if (manager == null) return ValidationProblem(ModelState);
        var restaurant = await restaurants.CreateAsync(request.Restaurant, manager.Id);
        await transaction.CommitAsync();
        return Ok(restaurant);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("api/manager/restaurants/{id:int}/chefs")]
    public async Task<IActionResult> AddChef(int id, RegisterRequest request)
    {
        if (!await db.Restaurants.AnyAsync(r => r.Id == id && r.ManagerId == ManagerId))
            return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var chef = await CreateStaff(request, "Chef");
        if (chef == null) return ValidationProblem(ModelState);
        var assignment = await chefs.AssignChefAsync(id, ManagerId, chef.Id);
        if (assignment == null) return NotFound();
        await transaction.CommitAsync();
        return Ok(assignment);
    }

    private async Task<ApplicationUser?> CreateStaff(RegisterRequest request, string role)
    {
        var user = new ApplicationUser { FullName = request.FullName.Trim(),
            UserName = request.Email, Email = request.Email, IsActive = true,
            CreatedAtUtc = DateTime.UtcNow };
        var result = await users.CreateAsync(user, request.Password);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, role);
        if (result.Succeeded) return user;
        foreach (var error in result.Errors) ModelState.AddModelError("account", error.Description);
        return null;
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
