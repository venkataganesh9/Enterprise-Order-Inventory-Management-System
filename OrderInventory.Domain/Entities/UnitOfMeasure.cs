using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>Unit a product is counted in, e.g. EA (each), BOX, KG.</summary>
public class UnitOfMeasure : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
