using Inventory.Application.Dtos;

namespace Inventory.Application.Services.Interfaces
{
    public interface IProductService
    {
        Task<PagedResult<ProductDto>> SearchAsync(ProductQuery query, CancellationToken ct);
        Task<ProductDto> GetAsync(int id, CancellationToken ct);
        Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken ct);
        Task<ProductDto> UpdateAsync(int id, SaveProductRequest request, CancellationToken ct);
        Task DeleteAsync(int id, CancellationToken ct);
    }
}
