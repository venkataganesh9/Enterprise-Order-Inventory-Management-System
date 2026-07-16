using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>Header recording a receiving event against a purchase order.</summary>
public class GoodsReceipt : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public string GrnNumber { get; set; } = string.Empty;
    public DateTime ReceiptDate { get; set; } = DateTime.UtcNow;
    public string? ReceivedByUserId { get; set; }
    public string? Notes { get; set; }

    public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
}
