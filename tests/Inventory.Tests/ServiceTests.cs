using Inventory.Application.Common;
using Inventory.Application.Dtos;
using Inventory.Application.Services;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

/// <summary>Pruebas de servicios sobre SQLite en memoria (misma capa EF que en producción).</summary>
public sealed class TestFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    public AppDbContext Db { get; }
    public ProductService Products { get; }

    public TestFixture()
    {
        _connection.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        Db.Database.EnsureCreated();
        Db.Suppliers.AddRange(new Supplier { Name = "A" }, new Supplier { Name = "B" });
        Db.SaveChanges();
        Products = new ProductService(new ProductRepository(Db), new SupplierRepository(Db), Db);
    }

    public static SaveProductRequest Request(string sku = "sku-1", params (int supplier, string lot, decimal price, int stock)[] offers) => new()
    {
        Name = "Monitor",
        Sku = sku,
        Offers = (offers.Length == 0 ? new (int supplier, string lot, decimal price, int stock)[] { (1, "L1", 250m, 10) } : offers)
            .Select(o => new OfferRequest { SupplierId = o.supplier, LotNumber = o.lot, Price = o.price, Stock = o.stock })
            .ToList()
    };

    public void Dispose() { Db.Dispose(); _connection.Dispose(); }
}

public class ProductServiceTests
{
    [Fact]
    public async Task Create_normalizes_sku_and_returns_price_range_and_total_stock()
    {
        using var f = new TestFixture();

        var created = await f.Products.CreateAsync(
            TestFixture.Request("mon-4k", (1, "l1", 250m, 10), (2, "l1", 300m, 5)), default);

        Assert.Equal("MON-4K", created.Sku);
        Assert.Equal(15, created.TotalStock);
        Assert.Equal(250m, created.MinPrice);
        Assert.Equal(300m, created.MaxPrice);
        Assert.Equal(2, created.Offers.Count);
    }

    [Fact]
    public async Task Create_with_duplicated_sku_throws_conflict()
    {
        using var f = new TestFixture();
        await f.Products.CreateAsync(TestFixture.Request("DUP"), default);

        await Assert.ThrowsAsync<ConflictException>(() => f.Products.CreateAsync(TestFixture.Request("dup"), default));
    }

    [Fact]
    public async Task Create_with_same_supplier_and_lot_twice_throws_bad_request()
    {
        using var f = new TestFixture();
        var req = TestFixture.Request("X", (1, "L1", 10m, 1), (1, "l1", 20m, 2));

        await Assert.ThrowsAsync<BadRequestException>(() => f.Products.CreateAsync(req, default));
    }

    [Fact]
    public async Task Create_with_unknown_supplier_throws_bad_request()
    {
        using var f = new TestFixture();
        var req = TestFixture.Request("X", (99, "L1", 10m, 1));

        await Assert.ThrowsAsync<BadRequestException>(() => f.Products.CreateAsync(req, default));
    }

    [Fact]
    public async Task Update_syncs_offers_updating_adding_and_removing()
    {
        using var f = new TestFixture();
        var created = await f.Products.CreateAsync(
            TestFixture.Request("S1", (1, "L1", 100m, 1), (2, "L1", 200m, 2)), default);

        // L1/A cambia de precio, L1/B desaparece, aparece L2/A.
        var updated = await f.Products.UpdateAsync(created.Id,
            TestFixture.Request("S1", (1, "L1", 111m, 7), (1, "L2", 50m, 3)), default);

        Assert.Equal(2, updated.Offers.Count);
        Assert.Contains(updated.Offers, o => o.SupplierId == 1 && o.LotNumber == "L1" && o.Price == 111m && o.Stock == 7);
        Assert.Contains(updated.Offers, o => o.SupplierId == 1 && o.LotNumber == "L2");
        Assert.DoesNotContain(updated.Offers, o => o.SupplierId == 2);
    }

    [Fact]
    public async Task Search_filters_pages_and_sorts()
    {
        using var f = new TestFixture();
        await f.Products.CreateAsync(TestFixture.Request("A-1"), default);
        await f.Products.CreateAsync(TestFixture.Request("B-2", (2, "L1", 5m, 1)), default);
        await f.Products.CreateAsync(TestFixture.Request("C-3"), default);

        var bySupplier = await f.Products.SearchAsync(new ProductQuery { SupplierId = 2 }, default);
        Assert.Single(bySupplier.Items);

        var page = await f.Products.SearchAsync(new ProductQuery { PageSize = 2, SortBy = "sku", Desc = true }, default);
        Assert.Equal(3, page.Total);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal("C-3", page.Items[0].Sku);
    }

    [Fact]
    public async Task Delete_removes_product_and_missing_id_throws_not_found()
    {
        using var f = new TestFixture();
        var created = await f.Products.CreateAsync(TestFixture.Request("DEL"), default);

        await f.Products.DeleteAsync(created.Id, default);

        await Assert.ThrowsAsync<NotFoundException>(() => f.Products.GetAsync(created.Id, default));
        await Assert.ThrowsAsync<NotFoundException>(() => f.Products.DeleteAsync(created.Id, default));
    }
}

public class AuthServiceTests
{
    private static (AuthService svc, TestFixture f) Build()
    {
        var f = new TestFixture();
        var hasher = new BCryptPasswordHasher();
        f.Db.Users.Add(new User { Username = "admin", FullName = "Admin", Role = Roles.Admin, PasswordHash = hasher.Hash("Secret123*") });
        f.Db.Users.Add(new User { Username = "off", FullName = "Off", PasswordHash = hasher.Hash("Secret123*"), IsActive = false });
        f.Db.SaveChanges();

        var tokens = new JwtTokenService(Options.Create(new JwtOptions { Key = new string('k', 40) }));
        return (new AuthService(new UserRepository(f.Db), hasher, tokens), f);
    }

    [Fact]
    public async Task Login_with_valid_credentials_returns_token()
    {
        var (svc, f) = Build();
        using var _ = f;

        var res = await svc.LoginAsync(new LoginRequest("admin", "Secret123*"), default);

        Assert.False(string.IsNullOrWhiteSpace(res.Token));
        Assert.Equal(Roles.Admin, res.Role);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("nobody", "Secret123*")]
    [InlineData("off", "Secret123*")]
    public async Task Login_with_bad_credentials_or_inactive_user_throws(string user, string pass)
    {
        var (svc, f) = Build();
        using var _ = f;

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => svc.LoginAsync(new LoginRequest(user, pass), default));
    }
}
