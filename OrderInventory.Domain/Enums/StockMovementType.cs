namespace OrderInventory.Domain.Enums;

/// <summary>
/// Reason a stock movement was recorded. Every change to on-hand quantity
/// is written to the StockMovement ledger with one of these types.
/// </summary>
public enum StockMovementType
{
    Purchase = 0,      // goods received against a purchase order
    Sale = 1,          // stock shipped against a sales order
    Adjustment = 2,    // manual correction (cycle count, damage, etc.)
    TransferIn = 3,
    TransferOut = 4,
    ReturnIn = 5,
    ReturnOut = 6
}
