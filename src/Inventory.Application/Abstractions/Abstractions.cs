using Inventory.Application.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Abstractions;

public interface IProductRepository
{
    /// <summary>Carga el producto con sus ofertas, con tracking, para modificarlo.</summary>
    Task<Product?> GetForUpdateAsync(int id, CancellationToken ct);
    Task<ProductDto?> GetDtoAsync(int id, CancellationToken ct);
    Task<PagedResult<ProductDto>> SearchAsync(ProductQuery query, CancellationToken ct);
    Task<bool> SkuExistsAsync(string sku, int? excludeId, CancellationToken ct);
    void Add(Product product);
    void Remove(Product product);
}

public interface ISupplierRepository
{
    Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct);
    Task<Supplier?> GetForUpdateAsync(int id, CancellationToken ct);
    Task<SupplierDto?> GetDtoAsync(int id, CancellationToken ct);
    void Add(Supplier supplier);
    Task<HashSet<int>> ExistingIdsAsync(IEnumerable<int> ids, CancellationToken ct);
    Task<bool> SupplierExistsByNameAsync(string name, int? excludeId, CancellationToken ct);
}

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) Create(User user);
}
