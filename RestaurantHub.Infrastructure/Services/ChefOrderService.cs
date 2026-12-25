
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class ChefOrderService : IChefOrderService
{
    private readonly RestaurantDbContext _context;
    private readonly IOrderNotificationService _notificationService;

    public ChefOrderService(
        RestaurantDbContext context,
        IOrderNotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<List<OrderDto>> GetMyOrdersAsync(string chefId)
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Where(order =>
                order.AssignedChefId == chefId &&
                order.Restaurant.Chefs.Any(chef =>
                    chef.ChefId == chefId) &&
                (order.Status == OrderStatus.Accepted ||
                 order.Status == OrderStatus.Preparing ||
                 order.Status == OrderStatus.Ready))
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderDto
            {
                Id = order.Id,
                RestaurantId = order.RestaurantId,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                CreatedAtUtc = order.CreatedAtUtc,

                Items = order.Items.Select(item => new OrderItemDto
                {
                    MenuItemId = item.MenuItemId ?? 0,
                    MenuItemName = item.MenuItemName,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    LineTotal = item.LineTotal
                }).ToList()
            })
            .ToListAsync();

        return orders;
    }

    public async Task<OrderDto?> UpdateStatusAsync(
        int orderId,
        string chefId,
        OrderStatus newStatus)
    {
        if (newStatus != OrderStatus.Preparing &&
            newStatus != OrderStatus.Ready)
        {
            throw new ArgumentException(
                "Chef can only start preparing or mark an order as ready.");
        }

        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.Restaurant)
            .FirstOrDefaultAsync(o =>
                o.Id == orderId &&
                o.AssignedChefId == chefId &&
                o.Restaurant.Chefs.Any(chef =>
                    chef.ChefId == chefId));

        if (order == null)
        {
            return null;
        }

        if (newStatus == OrderStatus.Preparing &&
            order.Status != OrderStatus.Accepted)
        {
            throw new InvalidOperationException(
                "Only accepted orders can be moved to preparing.");
        }

        if (newStatus == OrderStatus.Ready &&
            order.Status != OrderStatus.Preparing)
        {
            throw new InvalidOperationException(
                "Only preparing orders can be marked as ready.");
        }

        var changed = await _context.Orders
            .Where(o => o.Id == orderId && o.AssignedChefId == chefId &&
                o.Status == order.Status && o.Restaurant.Chefs.Any(c => c.ChefId == chefId))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, newStatus));
        if (changed == 0) return null;
        order.Status = newStatus;

        var result = new OrderDto
        {
            Id = order.Id,
            RestaurantId = order.RestaurantId,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            CreatedAtUtc = order.CreatedAtUtc,

            Items = order.Items.Select(item => new OrderItemDto
            {
                MenuItemId = item.MenuItemId ?? 0,
                MenuItemName = item.MenuItemName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                LineTotal = item.LineTotal
            }).ToList()
        };

        var notificationData = new
        {
            OrderId = order.Id,
            RestaurantId = order.RestaurantId,
            Status = order.Status.ToString(),
            Message = order.Status == OrderStatus.Preparing
                ? $"Your order #{order.Id} is now being prepared."
                : $"Your order #{order.Id} is ready!"
        };

        // Notify the customer.
        await _notificationService.NotifyUserAsync(
            order.CustomerId,
            "OrderStatusUpdated",
            notificationData);

        // Notify the restaurant manager.
        if (!string.IsNullOrWhiteSpace(order.Restaurant.ManagerId))
        {
            await _notificationService.NotifyUserAsync(
                order.Restaurant.ManagerId,
                "OrderStatusUpdated",
                notificationData);
        }

        return result;
    }
}
