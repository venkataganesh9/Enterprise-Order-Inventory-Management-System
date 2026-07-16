using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Infrastructure.Services;

/// <summary>
/// Generates formatted document numbers from the NumberSequences table.
/// Allocation is a single atomic UPDATE holding an update/serializable lock on the
/// module's row (mirroring the stored procedures), so concurrent callers cannot
/// read the same counter and mint duplicate numbers.
/// </summary>
public class NumberSequenceService : INumberSequenceService
{
    private const string AllocateSql = @"
DECLARE @next INT = NULL, @prefix NVARCHAR(20) = NULL, @pad INT = NULL;
UPDATE NumberSequences WITH (UPDLOCK, SERIALIZABLE)
   SET @next = NextNumber, @prefix = Prefix, @pad = Padding, NextNumber = NextNumber + 1
 WHERE Module = @module;
SET @Value = CASE WHEN @next IS NULL THEN NULL
                  ELSE @prefix + '-' + RIGHT(REPLICATE('0', @pad) + CAST(@next AS NVARCHAR(20)), @pad)
             END;";

    private readonly IAppDbContext _context;

    public NumberSequenceService(IAppDbContext context) => _context = context;

    public async Task<string> NextAsync(string module, CancellationToken ct = default)
    {
        var value = await AllocateAsync(module, ct);
        if (value is not null) return value;

        // The sequence row didn't exist yet (the seeder normally pre-creates SO/PO/GRN).
        // Create it, tolerating a concurrent create, then allocate atomically.
        if (!await _context.NumberSequences.AnyAsync(n => n.Module == module, ct))
        {
            _context.NumberSequences.Add(new NumberSequence { Module = module, Prefix = module, NextNumber = 1, Padding = 6 });
            try { await _context.SaveChangesAsync(ct); }
            catch (DbUpdateException) { /* another request created it first — fine */ }
        }

        return await AllocateAsync(module, ct) ?? $"{module}-000001";
    }

    private async Task<string?> AllocateAsync(string module, CancellationToken ct)
    {
        var moduleParam = new SqlParameter("@module", module);
        var valueParam = new SqlParameter("@Value", SqlDbType.NVarChar, 40) { Direction = ParameterDirection.Output };
        await _context.Database.ExecuteSqlRawAsync(AllocateSql, new object[] { moduleParam, valueParam }, ct);
        return valueParam.Value as string;
    }
}
