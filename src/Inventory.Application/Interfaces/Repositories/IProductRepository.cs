using Inventory.Application.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces.Repositories
{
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
}
