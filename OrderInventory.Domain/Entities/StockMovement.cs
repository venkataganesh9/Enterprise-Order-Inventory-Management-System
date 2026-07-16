using OrderInventory.Domain.Common;
using OrderInventory.Domain.Enums;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// Immutable ledger row capturing every change to on-hand quantity. Positive
/// <see cref="Quantity"/> increases stock, negative decreases it. The ledger is
/// the audit trail behind real-time stock adjustments.
/// </summary>
public class StockMovement : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public StockMovementType MovementType { get; set; }

    /// <summary>Signed quantity delta applied to on-hand stock.</summary>
    public int Quantity { get; set; }

    /// <summary>Document reference that caused the movement, e.g. "SO-1001".</summary>
    public string? Reference { get; set; }

    public string? Notes { get; set; }

    public DateTime MovementDate { get; set; } = DateTime.UtcNow;

    public string? PerformedByUserId { get; set; }
}
