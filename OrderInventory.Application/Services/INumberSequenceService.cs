namespace OrderInventory.Application.Services;

public interface INumberSequenceService
{
    /// <summary>Returns the next formatted document number for a module, e.g. "SO-000123".</summary>
    Task<string> NextAsync(string module, CancellationToken ct = default);
}
