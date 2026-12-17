using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) Create(User user);
}
