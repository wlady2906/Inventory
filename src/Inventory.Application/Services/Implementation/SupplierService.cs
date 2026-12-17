using Inventory.Application.Common;
using Inventory.Application.Dtos;
using Inventory.Domain.Entities;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Application.Services.Interfaces;

namespace Inventory.Application.Services.Implementation;

public class SupplierService(ISupplierRepository suppliers, IUnitOfWork uow) : ISupplierService
{
    public async Task<SupplierDto> CreateAsync(SaveSupplierRequest request, CancellationToken ct)
    {
        if (await suppliers.SupplierExistsByNameAsync(request.Name, null, ct))
            throw new ConflictException($"Ya existe un proveedor con el nombre '{request.Name}'.");

        var supplier = new Supplier
        {
            Name = request.Name.Trim(),
        };

        suppliers.Add(supplier);
        await uow.SaveChangesAsync(ct);
        return await GetAsync(supplier.Id, ct);
    }

    public async Task<SupplierDto> GetAsync(int id, CancellationToken ct) =>
        await suppliers.GetDtoAsync(id, ct) ?? throw new NotFoundException($"No existe el proveedor con id {id}.");

    public Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct) => suppliers.ListAsync(ct);

    
    public async Task<SupplierDto> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken ct)
    {
        if (await suppliers.SupplierExistsByNameAsync(request.Name, id, ct))
            throw new ConflictException($"Ya existe un proveedor con el nombre '{request.Name}'.");

        var supplier = await suppliers.GetForUpdateAsync(id, ct) 
            ?? throw new NotFoundException($"No existe el proveedor con id {id}.");

        supplier.Name = request.Name.Trim();

        await uow.SaveChangesAsync(ct);
        return await GetAsync(supplier.Id, ct);
    }
}
