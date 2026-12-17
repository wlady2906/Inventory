namespace Inventory.Domain.Entities;

/// <summary>Producto del catálogo. Sus precios y stock viven en <see cref="ProductOffer"/>.</summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ProductOffer> Offers { get; set; } = new List<ProductOffer>();
}

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<ProductOffer> Offers { get; set; } = new List<ProductOffer>();
}

/// <summary>
/// Un mismo producto puede tener varias ofertas: una por combinación proveedor + lote,
/// cada una con su propio precio y stock.
/// </summary>
public class ProductOffer
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public string LotNumber { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;
    public bool IsActive { get; set; } = true;
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}
