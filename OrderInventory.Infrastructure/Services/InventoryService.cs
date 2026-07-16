using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Entities;
using OrderInventory.Domain.Enums;

namespace OrderInventory.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly IAppDbContext _context;

    public InventoryService(IAppDbContext context) => _context = context;

    public async Task<List<InventoryItemDto>> GetStockAsync(int? warehouseId = null, bool belowReorderOnly = false, CancellationToken ct = default)
    {
        var query = _context.InventoryItems
            .Include(i => i.Product)
            .Include(i => i.Warehouse)
            .AsNoTracking()
            .AsQueryable();

        if (warehouseId.HasValue)
            query = query.Where(i => i.WarehouseId == warehouseId.Value);

        if (belowReorderOnly)
            query = query.Where(i => i.QuantityOnHand <= i.Product.ReorderLevel);

        return await query
            .OrderBy(i => i.Product.Name)
            .Select(i => new InventoryItemDto(
                i.ProductId,
                i.Product.Sku,
                i.Product.Name,
                i.WarehouseId,
                i.Warehouse.Name,
                i.QuantityOnHand,
                i.QuantityReserved,
                i.QuantityOnHand - i.QuantityReserved,
                i.Product.ReorderLevel,
                i.QuantityOnHand <= i.Product.ReorderLevel))
            .ToListAsync(ct);
    }

    public async Task AdjustStockAsync(StockAdjustmentInput input, string? userId, CancellationToken ct = default)
    {
        var item = await _context.InventoryItems
            .FirstOrDefaultAsync(i => i.ProductId == input.ProductId && i.WarehouseId == input.WarehouseId, ct);

        if (item is null)
        {
            item = new InventoryItem
            {
                ProductId = input.ProductId,
                WarehouseId = input.WarehouseId,
                QuantityOnHand = 0
            };
            _context.InventoryItems.Add(item);
        }

        var newQty = item.QuantityOnHand + input.QuantityDelta;
        if (newQty < 0)
            throw new InvalidOperationException("Adjustment would drive on-hand stock negative.");

        item.QuantityOnHand = newQty;
        item.UpdatedAt = DateTime.UtcNow;

        _context.StockMovements.Add(new StockMovement
        {
            ProductId = input.ProductId,
            WarehouseId = input.WarehouseId,
            MovementType = StockMovementType.Adjustment,
            Quantity = input.QuantityDelta,
            Reference = "ADJ",
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? input.Reason : $"{input.Reason} - {input.Notes}",
            PerformedByUserId = userId,
            MovementDate = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(ct);
    }
}
