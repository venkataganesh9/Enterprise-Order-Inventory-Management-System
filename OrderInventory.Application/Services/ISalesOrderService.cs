using OrderInventory.Application.DTOs;

namespace OrderInventory.Application.Services;

public interface ISalesOrderService
{
    /// <summary>
    /// Places a sales order through the <c>usp_PlaceSalesOrder</c> stored procedure,
    /// which inserts the order + lines, decrements stock, and writes the movement
    /// ledger inside a single transaction (rejecting the order if stock is short).
    /// </summary>
    Task<SalesOrderResult> PlaceOrderAsync(SalesOrderInput input, string? userId, CancellationToken ct = default);
}
