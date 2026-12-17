using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

/// <summary>Inserta usuarios, proveedores y productos de ejemplo la primera vez.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new User { Username = "admin", FullName = "Administrador", Role = Roles.Admin, PasswordHash = hasher.Hash("Admin123*") },
                new User { Username = "user", FullName = "Usuario Demo", Role = Roles.User, PasswordHash = hasher.Hash("User123*") });
        }

        if (!await db.Suppliers.AnyAsync())
        {
            db.Suppliers.AddRange(
                new Supplier { Name = "Proveedor A" },
                new Supplier { Name = "Proveedor B" },
                new Supplier { Name = "Proveedor C" });
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var s = await db.Suppliers.OrderBy(x => x.Id).ToListAsync();

            db.Products.Add(new Product
            {
                Name = "Monitor 50 pulgadas 4K", Sku = "MON-50-4K", Description = "Monitor UHD 4K",
                Offers =
                {
                    new ProductOffer { SupplierId = s[0].Id, LotNumber = "L-001", Price = 250m, Stock = 20 },
                    new ProductOffer { SupplierId = s[1].Id, LotNumber = "L-001", Price = 300m, Stock = 10 },
                    new ProductOffer { SupplierId = s[2].Id, LotNumber = "L-001", Price = 200m, Stock = 5 }
                }
            });
            db.Products.Add(new Product
            {
                Name = "Equipo de Sonido 20000", Sku = "SND-20000", Description = "Equipo de sonido 20000 W PMPO",
                Offers =
                {
                    new ProductOffer { SupplierId = s[0].Id, LotNumber = "L-010", Price = 150m, Stock = 15 },
                    new ProductOffer { SupplierId = s[1].Id, LotNumber = "L-010", Price = 200m, Stock = 8 },
                    new ProductOffer { SupplierId = s[2].Id, LotNumber = "L-011", Price = 100m, Stock = 30 }
                }
            });
        }

        await db.SaveChangesAsync();
    }
}
