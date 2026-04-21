using System.ComponentModel.DataAnnotations;

namespace ProductCatalog.Models;

public enum TransactionType { StockIn, StockOut, Adjustment }

public class StockTransaction
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public TransactionType Type { get; set; }

    /// <summary>Positive = added, negative = removed</summary>
    public int Quantity { get; set; }

    /// <summary>Stock level after this transaction</summary>
    public int StockAfter { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}