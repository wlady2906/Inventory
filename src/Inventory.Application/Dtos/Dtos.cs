using System.ComponentModel.DataAnnotations;

namespace Inventory.Application.Dtos;

public record LoginRequest(
    [Required, StringLength(50)] string Username,
    [Required, StringLength(100)] string Password);

public record LoginResponse(string Token, DateTime ExpiresAtUtc, string Username, string FullName, string Role);

public record SupplierDto(int Id, string Name);

public record ProductOfferDto(int Id, int SupplierId, string SupplierName, string LotNumber, decimal Price, int Stock);

public record ProductDto(
    int Id,
    string Name,
    string Description,
    string Sku,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    int TotalStock,
    decimal? MinPrice,
    decimal? MaxPrice,
    decimal? AvgPrice,
    IReadOnlyList<ProductOfferDto> Offers);

public class OfferRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Debe indicar un proveedor.")]
    public int SupplierId { get; set; }

    [Required(ErrorMessage = "El número de lote es obligatorio."), StringLength(50)]
    public string LotNumber { get; set; } = string.Empty;

    [Range(0.01, 9999999, ErrorMessage = "El precio debe ser mayor que cero.")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }
}

/// <summary>Se usa tanto para crear como para actualizar un producto.</summary>
public class SaveProductRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "El SKU es obligatorio."), StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    [MinLength(1, ErrorMessage = "El producto debe tener al menos una oferta de proveedor.")]
    public List<OfferRequest> Offers { get; set; } = new();
}

/// <summary>Se usa tanto para crear como para actualizar un proveedor.</summary>
public class SaveSupplierRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(150)]
    public string Name { get; set; } = string.Empty;
}

public class ProductQuery
{
    public string? Search { get; set; }
    public int? SupplierId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    /// <summary>name | sku | createdAt (por defecto name)</summary>
    public string? SortBy { get; set; }
    public bool Desc { get; set; }
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
