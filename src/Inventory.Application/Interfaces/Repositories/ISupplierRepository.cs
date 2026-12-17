using Inventory.Application.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces.Repositories
{
    public interface ISupplierRepository
    {
        Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct);
        Task<Supplier?> GetForUpdateAsync(int id, CancellationToken ct);
        Task<SupplierDto?> GetDtoAsync(int id, CancellationToken ct);
        void Add(Supplier supplier);
        Task<HashSet<int>> ExistingIdsAsync(IEnumerable<int> ids, CancellationToken ct);
        Task<bool> SupplierExistsByNameAsync(string name, int? excludeId, CancellationToken ct);
    }

}
