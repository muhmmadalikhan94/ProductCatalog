using Microsoft.EntityFrameworkCore;
using ProductCatalog.Models;

namespace ProductCatalog.Data;

public class CatalogContext : DbContext
{
    public CatalogContext(DbContextOptions<CatalogContext> options) : base(options) { }

    public DbSet<Category>         Categories        => Set<Category>();
    public DbSet<Product>          Products          => Set<Product>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Unique SKU
        mb.Entity<Product>()
            .HasIndex(p => p.SKU)
            .IsUnique();

        // Unique category name
        mb.Entity<Category>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Price precision
        mb.Entity<Product>()
            .Property(p => p.Price)
            .HasColumnType("TEXT"); // SQLite stores as text; EF handles conversion

        // Cascade: deleting a category is blocked if products exist
        mb.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cascade: deleting a product removes its transactions
        mb.Entity<StockTransaction>()
            .HasOne(t => t.Product)
            .WithMany(p => p.StockTransactions)
            .HasForeignKey(t => t.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Seed ──────────────────────────────────────────────────────
        var now = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        mb.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Electronics",   Description = "Gadgets and electronic devices",    CreatedAt = now },
            new Category { Id = 2, Name = "Books",         Description = "Physical and digital books",         CreatedAt = now },
            new Category { Id = 3, Name = "Clothing",      Description = "Apparel and accessories",            CreatedAt = now },
            new Category { Id = 4, Name = "Home & Garden", Description = "Furniture, tools, and garden items", CreatedAt = now }
        );

        mb.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Wireless Mouse",        SKU = "ELEC-001", Price = 29.99m,  Stock = 150, CategoryId = 1, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Product { Id = 2, Name = "Mechanical Keyboard",   SKU = "ELEC-002", Price = 89.99m,  Stock = 80,  CategoryId = 1, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Product { Id = 3, Name = "USB-C Hub 7-in-1",      SKU = "ELEC-003", Price = 45.00m,  Stock = 5,   CategoryId = 1, IsActive = true, CreatedAt = now, UpdatedAt = now, Description = "7-port USB-C hub with HDMI and SD card reader" },
            new Product { Id = 4, Name = "Clean Code",            SKU = "BOOK-001", Price = 35.99m,  Stock = 200, CategoryId = 2, IsActive = true, CreatedAt = now, UpdatedAt = now, Description = "Robert C. Martin" },
            new Product { Id = 5, Name = "The Pragmatic Programmer", SKU = "BOOK-002", Price = 39.99m, Stock = 120, CategoryId = 2, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Product { Id = 6, Name = "Design Patterns",       SKU = "BOOK-003", Price = 49.99m,  Stock = 0,   CategoryId = 2, IsActive = false, CreatedAt = now, UpdatedAt = now, Description = "Gang of Four" },
            new Product { Id = 7, Name = "Cotton T-Shirt (M)",    SKU = "CLTH-001", Price = 19.99m,  Stock = 300, CategoryId = 3, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Product { Id = 8, Name = "Garden Trowel",         SKU = "HOME-001", Price = 12.50m,  Stock = 60,  CategoryId = 4, IsActive = true, CreatedAt = now, UpdatedAt = now }
        );
    }
}