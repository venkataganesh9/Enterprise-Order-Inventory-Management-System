using OrderInventory.Application.DTOs;

namespace OrderInventory.Application.Services;

public interface IPurchaseOrderService
{
    Task<int> CreateAsync(PurchaseOrderInput input, string? userId, CancellationToken ct = default);

    /// <summary>
    /// Receives goods against a purchase order via the <c>usp_ReceiveGoods</c> stored
    /// procedure: increments stock, records the goods-receipt note, updates received
    /// quantities and PO status inside a transaction.
    /// </summary>
    Task<ReceiveGoodsResult> ReceiveGoodsAsync(ReceiveGoodsInput input, string? userId, CancellationToken ct = default);
}
