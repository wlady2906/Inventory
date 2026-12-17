using Inventory.Application.Dtos;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence
{
    public class SupplierRepository(AppDbContext db) : ISupplierRepository
    {
        public async Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct) =>
            await db.Suppliers.AsNoTracking().OrderBy(s => s.Name)
                .Select(s => new SupplierDto(s.Id, s.Name)).ToListAsync(ct);

        public async Task<HashSet<int>> ExistingIdsAsync(IEnumerable<int> ids, CancellationToken ct)
        {
            var wanted = ids.Distinct().ToList();
            var found = await db.Suppliers.Where(s => wanted.Contains(s.Id)).Select(s => s.Id).ToListAsync(ct);
            return found.ToHashSet();
        }

        public async Task<SupplierDto?> GetDtoAsync(int id, CancellationToken ct)
        {
            var supplier = await db.Suppliers.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, ct);
            return supplier is null ? null : new SupplierDto(supplier.Id, supplier.Name);
        }

        public void Add(Supplier supplier) =>
            db.Suppliers.Add(supplier);

        public Task<Supplier?> GetForUpdateAsync(int id, CancellationToken ct) =>
            db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, ct);

        public Task<bool> SupplierExistsByNameAsync(string name, int? excludeId, CancellationToken ct)
            => db.Suppliers.AnyAsync(p => p.Name == name && (excludeId == null || p.Id != excludeId), ct);

    }
}
