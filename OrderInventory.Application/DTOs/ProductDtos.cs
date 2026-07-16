namespace OrderInventory.Application.DTOs;

public record ProductInput(
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    int UnitOfMeasureId,
    decimal UnitPrice,
    decimal UnitCost,
    int ReorderLevel,
    int ReorderQuantity,
    bool IsActive);

public record ProductListItem(
    int Id,
    string Sku,
    string Name,
    string CategoryName,
    decimal UnitPrice,
    int ReorderLevel,
    int TotalOnHand,
    bool IsActive);
