
using RestaurantHub.Domain.Entities;

namespace RestaurantHub.Application.Interfaces;

public interface ITokenService
{
    Task<string> GenerateTokenAsync(
        string userId,
        string email,
        string fullName,
        IList<string> roles);
}
