
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class ManagerOrderService : IManagerOrderService
{
    private readonly RestaurantDbContext _context;
    private readonly IOrderNotificationService _notificationService;

    public ManagerOrderService(
        RestaurantDbContext context,
        IOrderNotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<List<OrderDto>> GetOrdersAsync(string managerId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Where(order => order.Restaurant.ManagerId == managerId)
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderDto
            {
                Id = order.Id,
                AssignedChefId = order.AssignedChefId,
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
    }

    public async Task<OrderDto?> UpdateStatusAsync(
        int orderId,
        string managerId,
        OrderStatus newStatus)
    {
        // Validate requested Manager operation.
        if (newStatus != OrderStatus.Accepted &&
            newStatus != OrderStatus.Rejected &&
            newStatus != OrderStatus.Completed)
        {
            throw new ArgumentException(
                "Manager can only accept, reject, or complete an order.");
        }

        // Verify order ownership.
        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.Restaurant)
            .FirstOrDefaultAsync(o =>
                o.Id == orderId &&
                o.Restaurant.ManagerId == managerId);

        if (order == null)
        {
            return null;
        }

        // Validate allowed status transitions.
        bool isValidTransition = newStatus switch
        {
            OrderStatus.Accepted =>
                order.Status == OrderStatus.Pending,

            OrderStatus.Rejected =>
                order.Status == OrderStatus.Pending,

            OrderStatus.Completed =>
                order.Status == OrderStatus.Ready,

            _ => false
        };

        if (!isValidTransition)
        {
            var message = newStatus switch
            {
                OrderStatus.Completed =>
                    "Only ready orders can be completed.",

                OrderStatus.Accepted =>
                    "Only pending orders can be accepted.",

                OrderStatus.Rejected =>
                    "Only pending orders can be rejected.",

                _ => "Invalid order status transition."
            };

            throw new InvalidOperationException(message);
        }

        // Atomically update only if the order still has
        // the expected status.
        var expectedStatus = order.Status;

        var affectedRows = await _context.Orders
            .Where(o =>
                o.Id == orderId &&
                o.Restaurant.ManagerId == managerId &&
                o.Status == expectedStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, newStatus));

        if (affectedRows == 0)
        {
            throw new InvalidOperationException(
                "The order status has changed. Refresh and try again.");
        }

        // ExecuteUpdateAsync does not update tracked entities.
        order.Status = newStatus;

        var result = new OrderDto
        {
            Id = order.Id,
            AssignedChefId = order.AssignedChefId,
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

        // Prepare notification data.
        var notificationData = new
        {
            OrderId = order.Id,
            RestaurantId = order.RestaurantId,
            Status = order.Status.ToString(),
            Message = newStatus switch
            {
                OrderStatus.Accepted =>
                    $"Your order #{order.Id} has been accepted.",

                OrderStatus.Rejected =>
                    $"Your order #{order.Id} has been rejected.",

                OrderStatus.Completed =>
                    $"Your order #{order.Id} has been completed.",

                _ => string.Empty
            }
        };

        // Notify customer.
        await _notificationService.NotifyUserAsync(
            order.CustomerId,
            "OrderStatusUpdated",
            notificationData);

        // Notify Manager when an order is rejected.
        if (newStatus == OrderStatus.Rejected)
        {
            await _notificationService.NotifyUserAsync(
                managerId,
                "OrderStatusUpdated",
                notificationData);
        }

        return result;
    }
}
