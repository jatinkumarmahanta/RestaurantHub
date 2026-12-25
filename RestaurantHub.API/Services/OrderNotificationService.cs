
using Microsoft.AspNetCore.SignalR;
using RestaurantHub.API.Hubs;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.API.Services;

public class OrderNotificationService : IOrderNotificationService
{
    private readonly IHubContext<OrderHub> _hubContext;
    private readonly ILogger<OrderNotificationService> _logger;

    public OrderNotificationService(
        IHubContext<OrderHub> hubContext,
        ILogger<OrderNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyUserAsync(
        string userId,
        string eventName,
        object data)
    {
        try
        {
            await _hubContext.Clients
                .Group($"user-{userId}")
                .SendAsync(eventName, data);
        }
        catch (Exception ex)
        {
            // Notification failure should not undo a saved order.
            _logger.LogError(
                ex,
                "Failed to send {EventName} notification to user {UserId}",
                eventName,
                userId);
        }
    }
}
