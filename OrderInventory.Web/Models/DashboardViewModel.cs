using OrderInventory.Application.DTOs;

namespace OrderInventory.Web.Models;

public class DashboardViewModel
{
    public int ProductCount { get; set; }
    public int LowStockCount { get; set; }
    public int OpenPurchaseOrders { get; set; }
    public int OpenReorderAlerts { get; set; }
    public decimal TotalStockValue { get; set; }
    public List<InventoryItemDto> LowStockItems { get; set; } = new();
}
