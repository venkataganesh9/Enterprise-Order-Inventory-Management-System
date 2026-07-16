using Microsoft.AspNetCore.Mvc.Rendering;

namespace OrderInventory.Web.Models;

/// <summary>One selectable product row on an order-create grid.</summary>
public class OrderLineRow
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Available { get; set; }
    public decimal DefaultValue { get; set; }   // suggested price (sales) or cost (purchase)
    public int Quantity { get; set; }            // user input (0 = skip)
    public decimal UnitValue { get; set; }       // user input (price or cost)
}

public class SalesOrderFormViewModel
{
    public int CustomerId { get; set; }
    public int WarehouseId { get; set; }
    public string? Notes { get; set; }
    public SelectList? Customers { get; set; }
    public SelectList? Warehouses { get; set; }
    public List<OrderLineRow> Lines { get; set; } = new();
}

public class PurchaseOrderFormViewModel
{
    public int SupplierId { get; set; }
    public int WarehouseId { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public string? Notes { get; set; }
    public SelectList? Suppliers { get; set; }
    public SelectList? Warehouses { get; set; }
    public List<OrderLineRow> Lines { get; set; } = new();
}

public class ReceiveLineRow
{
    public int PurchaseOrderLineId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Ordered { get; set; }
    public int AlreadyReceived { get; set; }
    public int Outstanding { get; set; }
    public int ReceiveNow { get; set; }
}

public class ReceiveGoodsViewModel
{
    public int PurchaseOrderId { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public List<ReceiveLineRow> Lines { get; set; } = new();
}
