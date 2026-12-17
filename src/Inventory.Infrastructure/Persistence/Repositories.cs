using Inventory.Application.Abstractions;
using Inventory.Application.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetForUpdateAsync(int id, CancellationToken ct) =>
        db.Products.Include(p => p.Offers).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<ProductDto?> GetDtoAsync(int id, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Offers).ThenInclude(o => o.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? null : ToDto(product);
    }

    public async Task<PagedResult<ProductDto>> SearchAsync(ProductQuery q, CancellationToken ct)
    {
        IQueryable<Product> query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.Description.Contains(term));
        }

        if (q.SupplierId is not null && q.SupplierId > 0)
            query = query.Where(p => p.Offers.Any(o => o.SupplierId == q.SupplierId));

        query = (q.SortBy?.ToLowerInvariant(), q.Desc) switch
        {
            ("sku", false) => query.OrderBy(p => p.Sku),
            ("sku", true) => query.OrderByDescending(p => p.Sku),
            ("createdat", false) => query.OrderBy(p => p.CreatedAtUtc),
            ("createdat", true) => query.OrderByDescending(p => p.CreatedAtUtc),
            (_, true) => query.OrderByDescending(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var total = await query.CountAsync(ct);

        // Una sola consulta con proyección: no traemos columnas ni entidades que la pantalla no usa.
        // AsSplitQuery evita la explosión cartesiana al cargar las ofertas de cada producto.
        var itemsDto = await query
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(p => ToDto(
                p.Id, 
                p.Name, 
                p.Description, 
                p.Sku, 
                p.CreatedAtUtc, 
                p.UpdatedAtUtc,
                p.Offers
                    .Where(o => q.SupplierId == null || o.SupplierId == q.SupplierId).OrderBy(o => o.Supplier.Name).ThenBy(o => o.LotNumber)
                    .Select(o => new ProductOfferDto(o.Id, o.SupplierId, o.Supplier.Name, o.LotNumber, o.Price, o.Stock))
                    .ToList()
            ))
            .AsSplitQuery()
            .ToListAsync(ct);

        return new PagedResult<ProductDto>(itemsDto, total, q.Page, q.PageSize);
    }

    public Task<bool> SkuExistsAsync(string sku, int? excludeId, CancellationToken ct) =>
        db.Products.AnyAsync(p => p.Sku == sku && (excludeId == null || p.Id != excludeId), ct);

    public void Add(Product product) => db.Products.Add(product);
    public void Remove(Product product) => db.Products.Remove(product);

    private static ProductDto ToDto(Product p) => ToDto(
        p.Id, p.Name, p.Description, p.Sku, p.CreatedAtUtc, p.UpdatedAtUtc,
        p.Offers.OrderBy(o => o.Supplier.Name).ThenBy(o => o.LotNumber)
            .Select(o => new ProductOfferDto(o.Id, o.SupplierId, o.Supplier.Name, o.LotNumber, o.Price, o.Stock))
            .ToList());

    private static ProductDto ToDto(int id, string name, string description, string sku,
        DateTime createdAt, DateTime? updatedAt, List<ProductOfferDto> offers) =>
        new(id, name, description, sku, createdAt, updatedAt,
            offers.Sum(o => o.Stock),
            offers.Count == 0 ? null : offers.Min(o => o.Price),
            offers.Count == 0 ? null : offers.Max(o => o.Price),
            offers);
}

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

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username, ct);
}
