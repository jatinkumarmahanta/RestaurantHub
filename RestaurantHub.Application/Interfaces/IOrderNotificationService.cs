
namespace RestaurantHub.Application.Interfaces;

public interface IOrderNotificationService
{
    Task NotifyUserAsync(
        string userId,
        string eventName,
        object data);
}
