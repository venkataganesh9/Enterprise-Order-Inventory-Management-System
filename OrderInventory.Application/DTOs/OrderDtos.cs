namespace OrderInventory.Application.DTOs;

// ---- Sales ----
public record SalesOrderLineInput(int ProductId, int Quantity, decimal UnitPrice);

public record SalesOrderInput(
    int CustomerId,
    int WarehouseId,
    string? Notes,
    List<SalesOrderLineInput> Lines);

public record SalesOrderResult(bool Success, int SalesOrderId, string SoNumber, decimal TotalAmount, string? Error);

// ---- Purchasing ----
public record PurchaseOrderLineInput(int ProductId, int Quantity, decimal UnitCost);

public record PurchaseOrderInput(
    int SupplierId,
    int WarehouseId,
    DateTime? ExpectedDate,
    string? Notes,
    List<PurchaseOrderLineInput> Lines);

public record ReceiveLineInput(int PurchaseOrderLineId, int ProductId, int QuantityReceived);

public record ReceiveGoodsInput(int PurchaseOrderId, List<ReceiveLineInput> Lines);

public record ReceiveGoodsResult(bool Success, string GrnNumber, string? Error);
