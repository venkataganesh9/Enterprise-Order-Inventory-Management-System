using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Infrastructure.Services;

public class ReorderService : IReorderService
{
    private readonly IAppDbContext _context;

    public ReorderService(IAppDbContext context) => _context = context;

    public async Task<int> GenerateAlertsAsync(CancellationToken ct = default)
    {
        var countParam = new SqlParameter("@NewAlertCount", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await _context.Database.ExecuteSqlRawAsync(
            "EXEC dbo.usp_GenerateReorderAlerts @NewAlertCount OUTPUT",
            new[] { countParam }, ct);
        return countParam.Value is int c ? c : 0;
    }

    public async Task<List<ReorderAlert>> GetOpenAlertsAsync(CancellationToken ct = default)
        => await _context.ReorderAlerts
            .Include(a => a.Product)
            .Include(a => a.Warehouse)
            .Where(a => !a.IsResolved)
            .OrderByDescending(a => a.AlertDate)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<bool> ResolveAsync(int alertId, CancellationToken ct = default)
    {
        var alert = await _context.ReorderAlerts.FirstOrDefaultAsync(a => a.Id == alertId, ct);
        if (alert is null) return false;

        alert.IsResolved = true;
        alert.ResolvedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
