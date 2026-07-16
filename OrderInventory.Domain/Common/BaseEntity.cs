namespace OrderInventory.Domain.Common;

/// <summary>
/// Base class for all persisted entities. Provides the surrogate key and
/// audit timestamps that every table in the schema shares.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
