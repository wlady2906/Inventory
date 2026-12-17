using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await users.GetByUsernameAsync(request.Username.Trim(), ct);

        // Mismo error para usuario inexistente o clave incorrecta: no revelamos cuál falló.
        if (user is null || !user.IsActive || !hasher.Verify(request.Password, user.PasswordHash))
            throw new InvalidCredentialsException();

        var (token, expires) = tokens.Create(user);
        return new LoginResponse(token, expires, user.Username, user.FullName, user.Role);
    }
}

public interface IProductService
{
    Task<PagedResult<ProductDto>> SearchAsync(ProductQuery query, CancellationToken ct);
    Task<ProductDto> GetAsync(int id, CancellationToken ct);
    Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken ct);
    Task<ProductDto> UpdateAsync(int id, SaveProductRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class ProductService(IProductRepository products, ISupplierRepository suppliers, IUnitOfWork uow) : IProductService
{
    public Task<PagedResult<ProductDto>> SearchAsync(ProductQuery query, CancellationToken ct)
    {
        query.Page = Math.Max(1, query.Page);
        query.PageSize = Math.Clamp(query.PageSize, 1, 100);
        return products.SearchAsync(query, ct);
    }

    public async Task<ProductDto> GetAsync(int id, CancellationToken ct) =>
        await products.GetDtoAsync(id, ct) ?? throw new NotFoundException($"No existe el producto con id {id}.");

    public async Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, null, ct);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Sku = request.Sku.Trim().ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow,
            Offers = request.Offers.Select(ToEntity).ToList()
        };

        products.Add(product);
        await uow.SaveChangesAsync(ct);
        return await GetAsync(product.Id, ct);
    }

    public async Task<ProductDto> UpdateAsync(int id, SaveProductRequest request, CancellationToken ct)
    {
        var product = await products.GetForUpdateAsync(id, ct)
            ?? throw new NotFoundException($"No existe el producto con id {id}.");

        await ValidateAsync(request, id, ct);

        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();
        product.Sku = request.Sku.Trim().ToUpperInvariant();
        product.UpdatedAtUtc = DateTime.UtcNow;

        SyncOffers(product, request.Offers);

        await uow.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var product = await products.GetForUpdateAsync(id, ct)
            ?? throw new NotFoundException($"No existe el producto con id {id}.");

        products.Remove(product);
        await uow.SaveChangesAsync(ct);
    }

    // Reglas de negocio que no se pueden expresar con atributos.
    private async Task ValidateAsync(SaveProductRequest request, int? excludeId, CancellationToken ct)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await products.SkuExistsAsync(sku, excludeId, ct))
            throw new ConflictException($"Ya existe un producto con el SKU '{sku}'.");

        var duplicated = request.Offers
            .GroupBy(o => (o.SupplierId, Lot: o.LotNumber.Trim().ToUpperInvariant()))
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicated is not null)
            throw new BadRequestException(
                $"El lote '{duplicated.Key.Lot}' está repetido para el mismo proveedor.");

        var existing = await suppliers.ExistingIdsAsync(request.Offers.Select(o => o.SupplierId), ct);
        var missing = request.Offers.Select(o => o.SupplierId).Distinct().Where(s => !existing.Contains(s)).ToList();
        if (missing.Count > 0)
            throw new BadRequestException($"Proveedor(es) inexistente(s): {string.Join(", ", missing)}.");
    }

    /// <summary>Actualiza, agrega y elimina ofertas comparando por proveedor + lote.</summary>
    private static void SyncOffers(Product product, List<OfferRequest> incoming)
    {
        static (int, string) Key(int supplierId, string lot) => (supplierId, lot.Trim().ToUpperInvariant());

        var incomingByKey = incoming.ToDictionary(o => Key(o.SupplierId, o.LotNumber));

        foreach (var offer in product.Offers.ToList())
        {
            if (incomingByKey.TryGetValue(Key(offer.SupplierId, offer.LotNumber), out var data))
            {
                offer.Price = data.Price;
                offer.Stock = data.Stock;
            }
            else
            {
                product.Offers.Remove(offer);
            }
        }

        var currentKeys = product.Offers.Select(o => Key(o.SupplierId, o.LotNumber)).ToHashSet();
        foreach (var (key, data) in incomingByKey)
            if (!currentKeys.Contains(key))
                product.Offers.Add(ToEntity(data));
    }

    private static ProductOffer ToEntity(OfferRequest o) => new()
    {
        SupplierId = o.SupplierId,
        LotNumber = o.LotNumber.Trim().ToUpperInvariant(),
        Price = o.Price,
        Stock = o.Stock
    };
}

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken ct);
    Task<SupplierDto> GetAsync(int id, CancellationToken ct);
    Task<SupplierDto> CreateAsync(SaveSupplierRequest request, CancellationToken ct);
    Task<SupplierDto> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken ct);
}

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
