using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// A low-stock alert raised (by the reorder stored procedure) when a product's
/// on-hand quantity at a warehouse falls to or below its reorder level.
/// </summary>
public class ReorderAlert : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public int QuantityOnHand { get; set; }
    public int ReorderLevel { get; set; }
    public int SuggestedQuantity { get; set; }

    public DateTime AlertDate { get; set; } = DateTime.UtcNow;
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
