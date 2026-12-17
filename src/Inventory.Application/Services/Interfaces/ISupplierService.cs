using Inventory.Application.Dtos;

namespace Inventory.Application.Services.Interfaces
{
    public interface ISupplierService
    {
        Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct);
        Task<SupplierDto> GetAsync(int id, CancellationToken ct);
        Task<SupplierDto> CreateAsync(SaveSupplierRequest request, CancellationToken ct);
        Task<SupplierDto> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken ct);
    }
}
