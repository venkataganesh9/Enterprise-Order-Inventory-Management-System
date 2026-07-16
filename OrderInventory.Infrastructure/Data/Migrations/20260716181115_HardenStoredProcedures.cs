using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderInventory.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Hardens two stored procedures found by the readiness audit:
    ///   - usp_PlaceSalesOrder: makes the stock check + decrement atomic (guarded UPDATE +
    ///     row-count verification) so concurrent orders cannot oversell into negative on-hand.
    ///   - usp_ReceiveGoods: rejects receipt lines that don't belong to the PO and rejects
    ///     receiving more than the outstanding ordered quantity.
    /// Both procedures use CREATE OR ALTER, so applying this migration updates them in place.
    /// </summary>
    public partial class HardenStoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- usp_PlaceSalesOrder: atomic, concurrency-safe stock decrement ----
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

        SET @TotalAmount = (SELECT SUM(Quantity * UnitPrice) FROM @Lines);

        DECLARE @distinctProducts INT = (SELECT COUNT(*) FROM (SELECT DISTINCT ProductId FROM @Lines) d);

        -- Atomically decrement ONLY rows that still have enough on hand. The UPDATE takes
        -- update locks, so concurrent orders serialize per row and the loser sees the reduced
        -- quantity. If fewer product-rows update than requested, stock was short (or missing).
        ;WITH agg AS (SELECT ProductId, SUM(Quantity) AS Qty FROM @Lines GROUP BY ProductId)
        UPDATE i
           SET i.QuantityOnHand = i.QuantityOnHand - agg.Qty,
               i.UpdatedAt = SYSUTCDATETIME()
        FROM InventoryItems i
        INNER JOIN agg ON agg.ProductId = i.ProductId
        WHERE i.WarehouseId = @WarehouseId AND i.QuantityOnHand >= agg.Qty;

        IF @@ROWCOUNT <> @distinctProducts
        BEGIN
            ;THROW 51000, 'Insufficient stock for one or more products at the selected warehouse.', 1;
        END

        -- Allocate the SO number after the guard so rejected orders don't burn a number.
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

        INSERT INTO SalesOrders (SoNumber, CustomerId, WarehouseId, OrderDate, Status, TotalAmount, Notes, CreatedByUserId, CreatedAt)
        VALUES (@SoNumber, @CustomerId, @WarehouseId, SYSUTCDATETIME(), 1, @TotalAmount, @Notes, @UserId, SYSUTCDATETIME());
        SET @NewSalesOrderId = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO SalesOrderLines (SalesOrderId, ProductId, Quantity, UnitPrice, CreatedAt)
        SELECT @NewSalesOrderId, l.ProductId, l.Quantity, l.UnitPrice, SYSUTCDATETIME()
        FROM @Lines l;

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

            // ---- usp_ReceiveGoods: reject foreign lines and over-receipt ----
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

        -- Guard: every receipt line must belong to THIS purchase order.
        IF EXISTS (
            SELECT 1 FROM @Lines l
            LEFT JOIN PurchaseOrderLines pol ON pol.Id = l.PurchaseOrderLineId
            WHERE pol.Id IS NULL OR pol.PurchaseOrderId <> @PurchaseOrderId
        )
        BEGIN
            ;THROW 51003, 'A receipt line does not belong to this purchase order.', 1;
        END

        -- Guard: cannot receive more than the outstanding ordered quantity on any line.
        IF EXISTS (
            SELECT 1
            FROM (SELECT PurchaseOrderLineId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY PurchaseOrderLineId) l
            INNER JOIN PurchaseOrderLines pol ON pol.Id = l.PurchaseOrderLineId
            WHERE l.Qty > (pol.Quantity - pol.QuantityReceived)
        )
        BEGIN
            ;THROW 51002, 'Cannot receive more than the outstanding ordered quantity.', 1;
        END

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

        INSERT INTO GoodsReceipts (PurchaseOrderId, GrnNumber, ReceiptDate, ReceivedByUserId, CreatedAt)
        VALUES (@PurchaseOrderId, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME());
        DECLARE @GrId INT = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO GoodsReceiptLines (GoodsReceiptId, PurchaseOrderLineId, ProductId, QuantityReceived, CreatedAt)
        SELECT @GrId, l.PurchaseOrderLineId, l.ProductId, l.QuantityReceived, SYSUTCDATETIME()
        FROM @Lines l;

        ;WITH pl AS (SELECT PurchaseOrderLineId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY PurchaseOrderLineId)
        UPDATE pol
           SET pol.QuantityReceived = pol.QuantityReceived + pl.Qty,
               pol.UpdatedAt = SYSUTCDATETIME()
        FROM PurchaseOrderLines pol
        INNER JOIN pl ON pl.PurchaseOrderLineId = pol.Id;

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

        INSERT INTO StockMovements (ProductId, WarehouseId, MovementType, Quantity, Reference, MovementDate, PerformedByUserId, CreatedAt)
        SELECT l.ProductId, @WarehouseId, 0, l.QuantityReceived, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME()
        FROM @Lines l;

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore the original (pre-hardening) procedure definitions.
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

        INSERT INTO SalesOrders (SoNumber, CustomerId, WarehouseId, OrderDate, Status, TotalAmount, Notes, CreatedByUserId, CreatedAt)
        VALUES (@SoNumber, @CustomerId, @WarehouseId, SYSUTCDATETIME(), 1, @TotalAmount, @Notes, @UserId, SYSUTCDATETIME());
        SET @NewSalesOrderId = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO SalesOrderLines (SalesOrderId, ProductId, Quantity, UnitPrice, CreatedAt)
        SELECT @NewSalesOrderId, l.ProductId, l.Quantity, l.UnitPrice, SYSUTCDATETIME()
        FROM @Lines l;

        ;WITH agg AS (SELECT ProductId, SUM(Quantity) AS Qty FROM @Lines GROUP BY ProductId)
        UPDATE i
           SET i.QuantityOnHand = i.QuantityOnHand - agg.Qty,
               i.UpdatedAt = SYSUTCDATETIME()
        FROM InventoryItems i
        INNER JOIN agg ON agg.ProductId = i.ProductId
        WHERE i.WarehouseId = @WarehouseId;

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

        INSERT INTO GoodsReceipts (PurchaseOrderId, GrnNumber, ReceiptDate, ReceivedByUserId, CreatedAt)
        VALUES (@PurchaseOrderId, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME());
        DECLARE @GrId INT = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO GoodsReceiptLines (GoodsReceiptId, PurchaseOrderLineId, ProductId, QuantityReceived, CreatedAt)
        SELECT @GrId, l.PurchaseOrderLineId, l.ProductId, l.QuantityReceived, SYSUTCDATETIME()
        FROM @Lines l;

        ;WITH pl AS (SELECT PurchaseOrderLineId, SUM(QuantityReceived) AS Qty FROM @Lines GROUP BY PurchaseOrderLineId)
        UPDATE pol
           SET pol.QuantityReceived = pol.QuantityReceived + pl.Qty,
               pol.UpdatedAt = SYSUTCDATETIME()
        FROM PurchaseOrderLines pol
        INNER JOIN pl ON pl.PurchaseOrderLineId = pol.Id;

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

        INSERT INTO StockMovements (ProductId, WarehouseId, MovementType, Quantity, Reference, MovementDate, PerformedByUserId, CreatedAt)
        SELECT l.ProductId, @WarehouseId, 0, l.QuantityReceived, @GrnNumber, SYSUTCDATETIME(), @UserId, SYSUTCDATETIME()
        FROM @Lines l;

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
        }
    }
}
