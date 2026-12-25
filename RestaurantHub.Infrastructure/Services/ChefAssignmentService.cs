using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Infrastructure.Identity;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class ChefAssignmentService : IChefAssignmentService
{
    private readonly RestaurantDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChefAssignmentService(
        RestaurantDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<ChefAssignmentDto?> AssignChefAsync(
        int restaurantId,
        string managerId,
        string chefId)
    {
        // Verify that the restaurant belongs to this manager.
        var restaurant = await _context.Restaurants
            .FirstOrDefaultAsync(r =>
                r.Id == restaurantId &&
                r.ManagerId == managerId);

        if (restaurant == null)
            return null;

        // Verify that the user exists.
        var chef = await _userManager.FindByIdAsync(chefId);

        if (chef == null)
            throw new InvalidOperationException("Chef user not found.");

        // Verify that the user has the Chef role.
        if (!await _userManager.IsInRoleAsync(chef, "Chef"))
            throw new InvalidOperationException(
                "Selected user does not have the Chef role.");

        // Prevent duplicate assignments.
        var alreadyAssigned = await _context.RestaurantChefs
            .AnyAsync(rc =>
                rc.RestaurantId == restaurantId &&
                rc.ChefId == chefId);

        if (alreadyAssigned)
            throw new InvalidOperationException(
                "Chef is already assigned to this restaurant.");

        var assignment = new RestaurantChef
        {
            RestaurantId = restaurantId,
            ChefId = chefId
        };

        _context.RestaurantChefs.Add(assignment);

        await _context.SaveChangesAsync();

        return new ChefAssignmentDto
        {
            RestaurantId = restaurantId,
            ChefId = chef.Id,
            ChefName = chef.UserName,
            Email = chef.Email,
            AssignedAtUtc = assignment.AssignedAtUtc
        };
    }

    public async Task<List<ChefAssignmentDto>> GetAssignedChefsAsync(
        int restaurantId,
        string managerId)
    {
        // Verify restaurant ownership.
        var restaurantExists = await _context.Restaurants
            .AnyAsync(r =>
                r.Id == restaurantId &&
                r.ManagerId == managerId);

        if (!restaurantExists)
            return new List<ChefAssignmentDto>();

        var assignments = await _context.RestaurantChefs
            .Where(rc => rc.RestaurantId == restaurantId)
            .Join(
                _context.Users,
                rc => rc.ChefId,
                user => user.Id,
                (rc, user) => new ChefAssignmentDto
                {
                    RestaurantId = rc.RestaurantId,
                    ChefId = rc.ChefId,
                    ChefName = user.FullName,
                    Email = user.Email,
                    AssignedAtUtc = rc.AssignedAtUtc
                })
            .OrderBy(x => x.ChefName)
            .ToListAsync();

        return assignments;
    }

    public async Task<bool> RemoveChefAsync(
        int restaurantId,
        string managerId,
        string chefId)
    {
        // Verify restaurant ownership.
        var restaurantExists = await _context.Restaurants
            .AnyAsync(r =>
                r.Id == restaurantId &&
                r.ManagerId == managerId);

        if (!restaurantExists)
            return false;

        var assignment = await _context.RestaurantChefs
            .FirstOrDefaultAsync(rc =>
                rc.RestaurantId == restaurantId &&
                rc.ChefId == chefId);

        if (assignment == null)
            return false;

        if (await _context.Orders.AnyAsync(o => o.RestaurantId == restaurantId &&
            o.AssignedChefId == chefId && (o.Status == RestaurantHub.Domain.Enums.OrderStatus.Accepted ||
            o.Status == RestaurantHub.Domain.Enums.OrderStatus.Preparing)))
            throw new InvalidOperationException("Reassign accepted orders and finish cooking before removing this chef.");

        _context.RestaurantChefs.Remove(assignment);

        await _context.SaveChangesAsync();

        return true;
    }
}