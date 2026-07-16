using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

public class PurchaseOrderLine : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public int QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }

    public decimal LineTotal => Quantity * UnitCost;
}
