using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;

namespace OrderInventory.Infrastructure.Services;

/// <summary>
/// Places sales orders through the <c>usp_PlaceSalesOrder</c> stored procedure.
/// The order lines are passed as a table-valued parameter (dbo.SalesOrderLineType)
/// so the whole order — header, lines, stock decrement and movement ledger — is
/// inserted set-based inside one transaction. Stock shortfalls raise a SQL error
/// which surfaces here as a failed result.
/// </summary>
public class SalesOrderService : ISalesOrderService
{
    private readonly IAppDbContext _context;

    public SalesOrderService(IAppDbContext context) => _context = context;

    public async Task<SalesOrderResult> PlaceOrderAsync(SalesOrderInput input, string? userId, CancellationToken ct = default)
    {
        if (input.Lines is null || input.Lines.Count == 0)
            return new SalesOrderResult(false, 0, string.Empty, 0m, "Order must contain at least one line.");

        var lineTable = new DataTable();
        lineTable.Columns.Add("ProductId", typeof(int));
        lineTable.Columns.Add("Quantity", typeof(int));
        lineTable.Columns.Add("UnitPrice", typeof(decimal));
        foreach (var line in input.Lines)
            lineTable.Rows.Add(line.ProductId, line.Quantity, line.UnitPrice);

        var pCustomer = new SqlParameter("@CustomerId", SqlDbType.Int) { Value = input.CustomerId };
        var pWarehouse = new SqlParameter("@WarehouseId", SqlDbType.Int) { Value = input.WarehouseId };
        var pNotes = new SqlParameter("@Notes", SqlDbType.NVarChar, 500) { Value = (object?)input.Notes ?? DBNull.Value };
        var pUser = new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = (object?)userId ?? DBNull.Value };
        var pLines = new SqlParameter("@Lines", SqlDbType.Structured) { TypeName = "dbo.SalesOrderLineType", Value = lineTable };
        var pOrderId = new SqlParameter("@NewSalesOrderId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var pSoNumber = new SqlParameter("@SoNumber", SqlDbType.NVarChar, 40) { Direction = ParameterDirection.Output };
        var pTotal = new SqlParameter("@TotalAmount", SqlDbType.Decimal) { Precision = 18, Scale = 2, Direction = ParameterDirection.Output };

        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC dbo.usp_PlaceSalesOrder @CustomerId, @WarehouseId, @Notes, @UserId, @Lines, " +
                "@NewSalesOrderId OUTPUT, @SoNumber OUTPUT, @TotalAmount OUTPUT",
                new object[] { pCustomer, pWarehouse, pNotes, pUser, pLines, pOrderId, pSoNumber, pTotal }, ct);

            var orderId = pOrderId.Value is int id ? id : 0;
            var soNumber = pSoNumber.Value as string ?? string.Empty;
            var total = pTotal.Value is decimal t ? t : 0m;
            return new SalesOrderResult(true, orderId, soNumber, total, null);
        }
        catch (SqlException ex)
        {
            // usp_PlaceSalesOrder raises a custom error (e.g. insufficient stock) that lands here.
            return new SalesOrderResult(false, 0, string.Empty, 0m, ex.Message);
        }
    }
}
