using OrderInventory.Application.DTOs;

namespace OrderInventory.Application.Services;

public interface IInventoryService
{
    Task<List<InventoryItemDto>> GetStockAsync(int? warehouseId = null, bool belowReorderOnly = false, CancellationToken ct = default);

    /// <summary>
    /// Applies a manual stock adjustment: updates the InventoryItem on-hand and
    /// writes a StockMovement ledger row, atomically.
    /// </summary>
    Task AdjustStockAsync(StockAdjustmentInput input, string? userId, CancellationToken ct = default);
}
