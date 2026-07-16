using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// A catalog item. Carries the reorder-point configuration
/// (<see cref="ReorderLevel"/> / <see cref="ReorderQuantity"/>) that drives
/// the low-stock alert generation.
/// </summary>
public class Product : BaseEntity
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int UnitOfMeasureId { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; } = null!;

    /// <summary>Default selling price.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Default purchase cost.</summary>
    public decimal UnitCost { get; set; }

    /// <summary>When on-hand quantity reaches this level, a reorder alert is raised.</summary>
    public int ReorderLevel { get; set; }

    /// <summary>Suggested quantity to reorder when the level is hit.</summary>
    public int ReorderQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
    public ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
}
