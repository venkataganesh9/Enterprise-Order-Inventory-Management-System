using OrderInventory.Domain.Common;
using OrderInventory.Domain.Enums;

namespace OrderInventory.Domain.Entities;

public class SalesOrder : BaseEntity
{
    public string SoNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public string? CreatedByUserId { get; set; }

    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
}
