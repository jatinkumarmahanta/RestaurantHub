
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly RestaurantDbContext _context;
    private readonly IOrderNotificationService _notificationService;

    public OrderService(RestaurantDbContext context, IOrderNotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<OrderDto?> CreateAsync(
        CreateOrderRequest request,
        string customerId)
    {

        // Prevent empty orders and duplicate menu item IDs.
        if (request.Items == null ||
            request.Items.Count == 0 ||
            request.Items.Any(item =>
                item.MenuItemId <= 0 ||
                item.Quantity < 1 ||
                item.Quantity > 100) ||
            request.Items
                .GroupBy(item => item.MenuItemId)
                .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Invalid order items.");
        }

        // Verify restaurant.
        var restaurant = await _context.Restaurants
            .FirstOrDefaultAsync(r =>
                r.Id == request.RestaurantId &&
                r.IsActive);

        if (restaurant == null)
        {
            return null;
        }

        // Fetch menu items from the database.
        var requestedItemIds = request.Items
            .Select(item => item.MenuItemId)
            .ToList();

        var menuItems = await _context.MenuItems
            .Where(item =>
                requestedItemIds.Contains(item.Id) &&
                item.RestaurantId == request.RestaurantId &&
                item.IsAvailable)
            .ToListAsync();

        // Ensure every requested item is valid.
        if (menuItems.Count != requestedItemIds.Count)
        {
            throw new ArgumentException(
                "One or more menu items are unavailable or invalid.");
        }

        var order = new Order
        {
            RestaurantId = request.RestaurantId,
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var requestItem in request.Items)
        {
            var menuItem = menuItems.First(
                item => item.Id == requestItem.MenuItemId);

            var lineTotal =
                menuItem.Price * requestItem.Quantity;

            order.Items.Add(new OrderItem
            {
                MenuItemId = menuItem.Id,
                MenuItemName = menuItem.Name,
                UnitPrice = menuItem.Price,
                Quantity = requestItem.Quantity,
                LineTotal = lineTotal
            });

            order.TotalAmount += lineTotal;
        }

        // Save order and items together.
        _context.Orders.Add(order);

        await _context.SaveChangesAsync();
        // Notify the restaurant manager about the new order.
        if (!string.IsNullOrWhiteSpace(restaurant.ManagerId))
        {
            await _notificationService.NotifyUserAsync(
                restaurant.ManagerId,
                "NewOrderReceived",
                new
                {
                    OrderId = order.Id,
                    RestaurantId = order.RestaurantId,
                    CustomerId = customerId,
                    TotalAmount = order.TotalAmount,
                    Status = order.Status.ToString(),
                    Message = $"New order #{order.Id} received."
                });
        }

        // Return order confirmation.
        return new OrderDto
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
    }
    public async Task<List<OrderDto>> GetMyOrdersAsync(
    string customerId)
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .Where(order => order.CustomerId == customerId)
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
    public async Task<OrderDto?> GetByIdAsync(
    int orderId,
    string customerId)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Where(order =>
                order.Id == orderId &&
                order.CustomerId == customerId)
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
            .FirstOrDefaultAsync();

        return order;
    }

    public async Task<OrderDto?> CancelAsync(
        int orderId,
        string customerId)
    {
        // Atomically cancel only an order owned by this customer
        // that is still Pending.
        var affectedRows = await _context.Orders
            .Where(order =>
                order.Id == orderId &&
                order.CustomerId == customerId &&
                order.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    order => order.Status,
                    OrderStatus.Cancelled));

        if (affectedRows == 0)
        {
            // Distinguish an unknown order from an invalid transition.
            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(order =>
                    order.Id == orderId &&
                    order.CustomerId == customerId);

            if (existingOrder == null)
            {
                return null;
            }

            throw new InvalidOperationException(
                "Only pending orders can be cancelled.");
        }

        // Load the updated order and restaurant details.
        var orderDetails = await _context.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Restaurant)
            .FirstAsync(order =>
                order.Id == orderId &&
                order.CustomerId == customerId);

        var notificationData = new
        {
            OrderId = orderDetails.Id,
            RestaurantId = orderDetails.RestaurantId,
            Status = OrderStatus.Cancelled.ToString(),
            Message = $"Order #{orderDetails.Id} has been cancelled."
        };

        // Notify the customer.
        await _notificationService.NotifyUserAsync(
            customerId,
            "OrderStatusUpdated",
            notificationData);

        // Notify the restaurant manager.
        if (!string.IsNullOrWhiteSpace(orderDetails.Restaurant.ManagerId))
        {
            await _notificationService.NotifyUserAsync(
                orderDetails.Restaurant.ManagerId,
                "OrderStatusUpdated",
                notificationData);
        }

        return new OrderDto
        {
            Id = orderDetails.Id,
            RestaurantId = orderDetails.RestaurantId,
            Status = orderDetails.Status,
            TotalAmount = orderDetails.TotalAmount,
            CreatedAtUtc = orderDetails.CreatedAtUtc,

            Items = orderDetails.Items.Select(item => new OrderItemDto
            {
                MenuItemId = item.MenuItemId ?? 0,
                MenuItemName = item.MenuItemName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                LineTotal = item.LineTotal
            }).ToList()
        };
    }

}
