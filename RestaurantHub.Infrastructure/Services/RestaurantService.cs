using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Infrastructure.Persistence;
using System.Security.Claims;

namespace RestaurantHub.Infrastructure.Services;

public class RestaurantService : IRestaurantService
{
    private readonly RestaurantDbContext _context;

    public RestaurantService(RestaurantDbContext context)
    {
        _context = context;
    }

    public async Task<RestaurantDto> CreateAsync(
        CreateRestaurantRequest request,
        string managerId)
    {
        var restaurant = new Restaurant
        {
            Name = request.Name,
            Description = request.Description,
            Address = request.Address,
            PhoneNumber = request.PhoneNumber,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            ManagerId = managerId
        };

        _context.Restaurants.Add(restaurant);

        await _context.SaveChangesAsync();

        return new RestaurantDto
        {
            Id = restaurant.Id,
            Name = restaurant.Name,
            Description = restaurant.Description,
            Address = restaurant.Address,
            PhoneNumber = restaurant.PhoneNumber,
            IsActive = restaurant.IsActive,
            CreatedAtUtc = restaurant.CreatedAtUtc
        };
    }

    public async Task<IReadOnlyList<RestaurantDto>> GetAllAsync()
    {
        return await _context.Restaurants
            .AsNoTracking()
            .Select(restaurant => new RestaurantDto
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Description = restaurant.Description,
                Address = restaurant.Address,
                PhoneNumber = restaurant.PhoneNumber,
                IsActive = restaurant.IsActive,
                CreatedAtUtc = restaurant.CreatedAtUtc
            })
            .ToListAsync();
    }
    public async Task<IReadOnlyList<RestaurantDto>> GetByManagerAsync(
    string managerId)
    {
        return await _context.Restaurants
            .AsNoTracking()
            .Where(restaurant => restaurant.ManagerId == managerId)
            .Select(restaurant => new RestaurantDto
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Description = restaurant.Description,
                Address = restaurant.Address,
                PhoneNumber = restaurant.PhoneNumber,
                IsActive = restaurant.IsActive,
                CreatedAtUtc = restaurant.CreatedAtUtc
            })
            .ToListAsync();
    }
}