using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductCatalog.Migrations
{
    [Migration("20250101000000_InitialCreate")]
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder m)
        {
            m.Sql(@"
                CREATE TABLE IF NOT EXISTS Categories (
                    Id          INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT    NOT NULL,
                    Description TEXT,
                    CreatedAt   TEXT    NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS IX_Categories_Name ON Categories(Name);
            ");

            m.Sql(@"
                CREATE TABLE IF NOT EXISTS Products (
                    Id          INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    Name        TEXT    NOT NULL,
                    Description TEXT,
                    SKU         TEXT    NOT NULL,
                    Price       TEXT    NOT NULL,
                    Stock       INTEGER NOT NULL,
                    IsActive    INTEGER NOT NULL,
                    CategoryId  INTEGER NOT NULL,
                    CreatedAt   TEXT    NOT NULL,
                    UpdatedAt   TEXT    NOT NULL,
                    FOREIGN KEY (CategoryId) REFERENCES Categories(Id) ON DELETE RESTRICT
                );
                CREATE UNIQUE INDEX IF NOT EXISTS IX_Products_SKU       ON Products(SKU);
                CREATE        INDEX IF NOT EXISTS IX_Products_CategoryId ON Products(CategoryId);
            ");

            m.Sql(@"
                CREATE TABLE IF NOT EXISTS StockTransactions (
                    Id         INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    ProductId  INTEGER NOT NULL,
                    Type       INTEGER NOT NULL,
                    Quantity   INTEGER NOT NULL,
                    StockAfter INTEGER NOT NULL,
                    Note       TEXT,
                    CreatedAt  TEXT    NOT NULL,
                    FOREIGN KEY (ProductId) REFERENCES Products(Id) ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS IX_StockTransactions_ProductId ON StockTransactions(ProductId);
            ");

            m.Sql(@"
                INSERT INTO Categories (Id, Name, Description, CreatedAt) VALUES
                (1, 'Electronics',   'Gadgets and electronic devices',    '2025-01-01 00:00:00'),
                (2, 'Books',         'Physical and digital books',         '2025-01-01 00:00:00'),
                (3, 'Clothing',      'Apparel and accessories',            '2025-01-01 00:00:00'),
                (4, 'Home & Garden', 'Furniture, tools, and garden items', '2025-01-01 00:00:00');
            ");

            m.Sql(@"
                INSERT INTO Products (Id, Name, Description, SKU, Price, Stock, IsActive, CategoryId, CreatedAt, UpdatedAt) VALUES
                (1, 'Wireless Mouse',           NULL,                                             'ELEC-001','29.99',150,1,1,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (2, 'Mechanical Keyboard',      NULL,                                             'ELEC-002','89.99', 80,1,1,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (3, 'USB-C Hub 7-in-1',         '7-port USB-C hub with HDMI and SD card reader', 'ELEC-003','45.00',  5,1,1,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (4, 'Clean Code',               'Robert C. Martin',                              'BOOK-001','35.99',200,1,2,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (5, 'The Pragmatic Programmer', NULL,                                             'BOOK-002','39.99',120,1,2,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (6, 'Design Patterns',          'Gang of Four',                                  'BOOK-003','49.99',  0,0,2,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (7, 'Cotton T-Shirt (M)',        NULL,                                             'CLTH-001','19.99',300,1,3,'2025-01-01 00:00:00','2025-01-01 00:00:00'),
                (8, 'Garden Trowel',             NULL,                                             'HOME-001','12.50', 60,1,4,'2025-01-01 00:00:00','2025-01-01 00:00:00');
            ");
        }

        protected override void Down(MigrationBuilder m)
        {
            m.Sql("DROP TABLE IF EXISTS StockTransactions;");
            m.Sql("DROP TABLE IF EXISTS Products;");
            m.Sql("DROP TABLE IF EXISTS Categories;");
        }
    }
}
