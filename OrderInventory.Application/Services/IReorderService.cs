using OrderInventory.Domain.Entities;

namespace OrderInventory.Application.Services;

public interface IReorderService
{
    /// <summary>
    /// Runs the <c>usp_GenerateReorderAlerts</c> stored procedure, which inserts a
    /// ReorderAlert for every product at or below its reorder level without an open
    /// alert. Returns the number of new alerts raised.
    /// </summary>
    Task<int> GenerateAlertsAsync(CancellationToken ct = default);

    Task<List<ReorderAlert>> GetOpenAlertsAsync(CancellationToken ct = default);
    Task<bool> ResolveAsync(int alertId, CancellationToken ct = default);
}
