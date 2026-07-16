using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// Per-module counter used to generate human-readable document numbers
/// (e.g. SO-000123, PO-000045, GRN-000012) atomically.
/// </summary>
public class NumberSequence : BaseEntity
{
    public string Module { get; set; } = string.Empty; // "SO", "PO", "GRN"
    public string Prefix { get; set; } = string.Empty;
    public int NextNumber { get; set; } = 1;
    public int Padding { get; set; } = 6;
}
