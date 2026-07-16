using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// Real-time stock level of a product at a warehouse. A unique constraint on
/// (ProductId, WarehouseId) guarantees a single row per product per location.
/// </summary>
public class InventoryItem : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public int QuantityOnHand { get; set; }
    public int QuantityReserved { get; set; }

    /// <summary>On-hand less reserved; not persisted.</summary>
    public int QuantityAvailable => QuantityOnHand - QuantityReserved;
}
