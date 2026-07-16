using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderInventory.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the table-valued parameter types and the transactional stored
    /// procedures that back real-time stock adjustment and reorder alerts:
    ///   - usp_PlaceSalesOrder    (TVP lines, decrements stock, rejects shortfalls)
    ///   - usp_ReceiveGoods       (TVP lines, increments stock, records GRN)
    ///   - usp_GenerateReorderAlerts (raises alerts for products at/below reorder level)
    /// </summary>
    public partial class AddStoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- Table-valued parameter types ----
            migrationBuilder.Sql(@"
CREATE TYPE dbo.SalesOrderLineType AS TABLE
(
    ProductId INT       NOT NULL,
    Quantity  INT       NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL
);");

            migrationBuilder.Sql(@"
CREATE TYPE dbo.GoodsReceiptLineType AS TABLE
(
    PurchaseOrderLineId INT NOT NULL,
    ProductId           INT NOT NULL,
    QuantityReceived    INT NOT NULL
);");

            // ---- Place a sales order (real-time stock OUT) ----
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_PlaceSalesOrder
    @CustomerId      INT,
    @WarehouseId     INT,
    @Notes           NVARCHAR(500) = NULL,
    @UserId          NVARCHAR(450) = NULL,
    @Lines           dbo.SalesOrderLineType READONLY,
    @NewSalesOrderId INT OUTPUT,
    @SoNumber        NVARCHAR(40) OUTPUT,
    @TotalAmount     DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Reject the order if any product's requested quantity exceeds on-hand stock.
        IF EXISTS (
            SELECT 1
            FROM (SELECT ProductId, SUM(Quantity) AS Qty FROM @Lines GROUP BY ProductId) l
            LEFT JOIN InventoryItems i
                   ON i.ProductId = l.ProductId AND i.WarehouseId = @WarehouseId
            WHERE ISNULL(i.QuantityOnHand, 0) < l.Qty
        )
        BEGIN
            ;THROW 51000, 'Insufficient stock for one or more products at the selected warehouse.', 1;
        END

        SET @TotalAmount = (SELECT SUM(Quantity * UnitPrice) FROM @Lines);

        -- Atomically allocate the next SO number from the sequence table.
        DECLARE @next INT = NULL, @prefix NVARCHAR(20) = 'SO', @pad INT = 6;
        UPDATE NumberSequences WITH (UPDLOCK, SERIALIZABLE)
           SET @next = NextNumber, @prefix = Prefix, @pad = Padding, NextNumber = NextNumber + 1
         WHERE Module = 'SO';
        IF @next IS NULL
        BEGIN
            SET @next = 1;
            INSERT INTO NumberSequences (Module, Prefix, NextNumber, Padding, CreatedAt)
            VALUES ('SO', 'SO', 2, 6, SYSUTCDATETIME());
        END
        SET @SoNumber = @prefix + '-' + RIGHT(REPLICATE('0', @pad) + CAST(@next AS NVARCHAR(20)), @pad);

        -- Header (Status 1 = Confirmed).
        INSERT INTO SalesOrders (SoNumber, CustomerId, WarehouseId, OrderDate, Status, TotalAmount, Notes, CreatedByUserId, CreatedAt)
        VALUES (@SoNumber, @CustomerId, @WarehouseId, SYSUTCDATETIME(), 1, @TotalAmount, @Notes, @UserId, SYSUTCDATETIME());
        SET @NewSalesOrderId = CAST(SCOPE_IDENTITY() AS INT);

        -- Lines.
        INSERT INTO SalesOrderLines (SalesOrderId, ProductId, Quantity, UnitPrice, CreatedAt)
        SELECT @NewSalesOrderId, l.ProductId, l.Quantity, l.UnitPrice, SYSUTCDATETIME()
        FROM @Lines l;

        -- Decrement on-hand stock (aggregated per product to be safe).
        ;WITH agg AS (SELECT ProductId, SUM(Quantity) AS Qty FROM @Lines GROUP BY ProductId)
        UPDATE i
           SET i.QuantityOnHand = i.QuantityOnHand - agg.Qty,
               i.UpdatedAt = SYSUTCDATETIME()
        FROM InventoryItems i
        INNER JOIN agg ON agg.ProductId = i.ProductId
        WHERE i.WarehouseId = @WarehouseId;

        -- Ledger rows (MovementType 1 = Sale, negative delta).
        INSERT INTO StockMovements (ProductId, WarehouseId, MovementType, Quantity, Reference, MovementDate, PerformedByUserId, CreatedAt)
        SELECT l.ProductId, @WarehouseId, 1, -l.Quantity, @SoNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME()
        FROM @Lines l;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");

            // ---- Receive goods against a purchase order (real-time stock IN) ----
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_ReceiveGoods
    @PurchaseOrderId INT,
    @UserId          NVARCHAR(450) = NULL,
    @Lines           dbo.GoodsReceiptLineType READONLY,
    @GrnNumber       NVARCHAR(40) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @WarehouseId INT;
        SELECT @WarehouseId = WarehouseId FROM PurchaseOrders WHERE Id = @PurchaseOrderId;
        IF @WarehouseId IS NULL
        BEGIN
            ;THROW 51001, 'Purchase order not found.', 1;
        END

        -- Allocate GRN number.
        DECLARE @next INT = NULL, @prefix NVARCHAR(20) = 'GRN', @pad INT = 6;
        UPDATE NumberSequences WITH (UPDLOCK, SERIALIZABLE)
           SET @next = NextNumber, @prefix = Prefix, @pad = Padding, NextNumber = NextNumber + 1
         WHERE Module = 'GRN';
        IF @next IS NULL
        BEGIN
            SET @next = 1;
            INSERT INTO NumberSequences (Module, Prefix, NextNumber, Padding, CreatedAt)
            VALUES ('GRN', 'GRN', 2, 6, SYSUTCDATETIME());
        END
        SET @GrnNumber = @prefix + '-' + RIGHT(REPLICATE('0', @pad) + CAST(@next AS NVARCHAR(20)), @pad);

        -- Goods receipt header + lines.
        INSERT INTO GoodsReceipts (PurchaseOrderId, GrnNumber, ReceiptDate, ReceivedByUserId, CreatedAt)
        VALUES (@PurchaseOrderId, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME());
        DECLARE @GrId INT = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO GoodsReceiptLines (GoodsReceiptId, PurchaseOrderLineId, ProductId, QuantityReceived, CreatedAt)
        SELECT @GrId, l.PurchaseOrderLineId, l.ProductId, l.QuantityReceived, SYSUTCDATETIME()
        FROM @Lines l;

        -- Update received quantities on the PO lines.
        ;WITH pl AS (SELECT PurchaseOrderLineId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY PurchaseOrderLineId)
        UPDATE pol
           SET pol.QuantityReceived = pol.QuantityReceived + pl.Qty,
               pol.UpdatedAt = SYSUTCDATETIME()
        FROM PurchaseOrderLines pol
        INNER JOIN pl ON pl.PurchaseOrderLineId = pol.Id;

        -- Increment on-hand stock; create the inventory row if it doesn't exist yet.
        ;WITH agg AS (SELECT ProductId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY ProductId)
        UPDATE i
           SET i.QuantityOnHand = i.QuantityOnHand + agg.Qty,
               i.UpdatedAt = SYSUTCDATETIME()
        FROM InventoryItems i
        INNER JOIN agg ON agg.ProductId = i.ProductId
        WHERE i.WarehouseId = @WarehouseId;

        INSERT INTO InventoryItems (ProductId, WarehouseId, QuantityOnHand, QuantityReserved, CreatedAt)
        SELECT agg.ProductId, @WarehouseId, agg.Qty, 0, SYSUTCDATETIME()
        FROM (SELECT ProductId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY ProductId) agg
        WHERE NOT EXISTS (
            SELECT 1 FROM InventoryItems i
            WHERE i.ProductId = agg.ProductId AND i.WarehouseId = @WarehouseId
        );

        -- Ledger rows (MovementType 0 = Purchase, positive delta).
        INSERT INTO StockMovements (ProductId, WarehouseId, MovementType, Quantity, Reference, MovementDate, PerformedByUserId, CreatedAt)
        SELECT l.ProductId, @WarehouseId, 0, l.QuantityReceived, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME()
        FROM @Lines l;

        -- Roll PO status forward: 3 = Received (all lines complete) else 2 = PartiallyReceived.
        UPDATE po
           SET po.Status = CASE WHEN NOT EXISTS (
                   SELECT 1 FROM PurchaseOrderLines x
                   WHERE x.PurchaseOrderId = @PurchaseOrderId AND x.QuantityReceived < x.Quantity
               ) THEN 3 ELSE 2 END,
               po.UpdatedAt = SYSUTCDATETIME()
        FROM PurchaseOrders po
        WHERE po.Id = @PurchaseOrderId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");

            // ---- Generate reorder alerts ----
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.usp_GenerateReorderAlerts
    @NewAlertCount INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO ReorderAlerts (ProductId, WarehouseId, QuantityOnHand, ReorderLevel, SuggestedQuantity, AlertDate, IsResolved, CreatedAt)
    SELECT i.ProductId, i.WarehouseId, i.QuantityOnHand, p.ReorderLevel, p.ReorderQuantity, SYSUTCDATETIME(), 0, SYSUTCDATETIME()
    FROM InventoryItems i
    INNER JOIN Products p ON p.Id = i.ProductId
    WHERE p.ReorderLevel > 0
      AND i.QuantityOnHand <= p.ReorderLevel
      AND NOT EXISTS (
          SELECT 1 FROM ReorderAlerts ra
          WHERE ra.ProductId = i.ProductId AND ra.WarehouseId = i.WarehouseId AND ra.IsResolved = 0
      );

    SET @NewAlertCount = @@ROWCOUNT;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_PlaceSalesOrder;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_ReceiveGoods;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_GenerateReorderAlerts;");
            migrationBuilder.Sql("DROP TYPE IF EXISTS dbo.SalesOrderLineType;");
            migrationBuilder.Sql("DROP TYPE IF EXISTS dbo.GoodsReceiptLineType;");
        }
    }
}
