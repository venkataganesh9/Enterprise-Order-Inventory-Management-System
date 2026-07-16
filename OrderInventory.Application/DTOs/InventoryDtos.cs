namespace OrderInventory.Application.DTOs;

public record InventoryItemDto(
    int ProductId,
    string Sku,
    string ProductName,
    int WarehouseId,
    string WarehouseName,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderLevel,
    bool BelowReorder);

/// <summary>A manual stock correction. Positive delta adds stock, negative removes.</summary>
public record StockAdjustmentInput(
    int ProductId,
    int WarehouseId,
    int QuantityDelta,
    string Reason,
    string? Notes);
