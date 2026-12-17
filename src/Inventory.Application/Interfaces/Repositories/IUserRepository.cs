using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces.Repositories
{
    public interface IUserRepository
    {
        Task<User?> GetByUsernameAsync(string username, CancellationToken ct);
    }
}
