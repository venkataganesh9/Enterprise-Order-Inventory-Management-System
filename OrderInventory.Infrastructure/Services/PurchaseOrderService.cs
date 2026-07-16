using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Entities;
using OrderInventory.Domain.Enums;

namespace OrderInventory.Infrastructure.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IAppDbContext _context;
    private readonly INumberSequenceService _numberSequence;

    public PurchaseOrderService(IAppDbContext context, INumberSequenceService numberSequence)
    {
        _context = context;
        _numberSequence = numberSequence;
    }

    /// <summary>
    /// Creates a draft purchase order in C# (no stock impact until goods are received).
    /// </summary>
    public async Task<int> CreateAsync(PurchaseOrderInput input, string? userId, CancellationToken ct = default)
    {
        var po = new PurchaseOrder
        {
            PoNumber = await _numberSequence.NextAsync("PO", ct),
            SupplierId = input.SupplierId,
            WarehouseId = input.WarehouseId,
            OrderDate = DateTime.UtcNow,
            ExpectedDate = input.ExpectedDate,
            Status = PurchaseOrderStatus.Submitted,
            Notes = input.Notes,
            CreatedByUserId = userId
        };

        foreach (var line in input.Lines)
        {
            po.Lines.Add(new PurchaseOrderLine
            {
                ProductId = line.ProductId,
                Quantity = line.Quantity,
                UnitCost = line.UnitCost
            });
        }
        po.TotalAmount = po.Lines.Sum(l => l.Quantity * l.UnitCost);

        _context.PurchaseOrders.Add(po);
        await _context.SaveChangesAsync(ct);
        return po.Id;
    }

    /// <summary>
    /// Receives goods against a PO through <c>usp_ReceiveGoods</c>, passing the received
    /// lines as a table-valued parameter. The proc increments stock, writes the movement
    /// ledger, records the goods-receipt note and updates PO status transactionally.
    /// </summary>
    public async Task<ReceiveGoodsResult> ReceiveGoodsAsync(ReceiveGoodsInput input, string? userId, CancellationToken ct = default)
    {
        if (input.Lines is null || input.Lines.Count == 0)
            return new ReceiveGoodsResult(false, string.Empty, "Nothing to receive.");

        var lineTable = new DataTable();
        lineTable.Columns.Add("PurchaseOrderLineId", typeof(int));
        lineTable.Columns.Add("ProductId", typeof(int));
        lineTable.Columns.Add("QuantityReceived", typeof(int));
        foreach (var line in input.Lines.Where(l => l.QuantityReceived > 0))
            lineTable.Rows.Add(line.PurchaseOrderLineId, line.ProductId, line.QuantityReceived);

        if (lineTable.Rows.Count == 0)
            return new ReceiveGoodsResult(false, string.Empty, "All received quantities are zero.");

        var pPoId = new SqlParameter("@PurchaseOrderId", SqlDbType.Int) { Value = input.PurchaseOrderId };
        var pUser = new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = (object?)userId ?? DBNull.Value };
        var pLines = new SqlParameter("@Lines", SqlDbType.Structured) { TypeName = "dbo.GoodsReceiptLineType", Value = lineTable };
        var pGrn = new SqlParameter("@GrnNumber", SqlDbType.NVarChar, 40) { Direction = ParameterDirection.Output };

        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC dbo.usp_ReceiveGoods @PurchaseOrderId, @UserId, @Lines, @GrnNumber OUTPUT",
                new object[] { pPoId, pUser, pLines, pGrn }, ct);

            return new ReceiveGoodsResult(true, pGrn.Value as string ?? string.Empty, null);
        }
        catch (SqlException ex)
        {
            return new ReceiveGoodsResult(false, string.Empty, ex.Message);
        }
    }
}
