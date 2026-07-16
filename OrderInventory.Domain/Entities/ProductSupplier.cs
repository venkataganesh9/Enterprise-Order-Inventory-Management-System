using OrderInventory.Domain.Common;

namespace OrderInventory.Domain.Entities;

/// <summary>
/// Join entity for the many-to-many between products and suppliers, carrying
/// supplier-specific catalog data (their SKU, negotiated cost, lead time).
/// </summary>
public class ProductSupplier : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public string? SupplierSku { get; set; }
    public decimal SupplierCost { get; set; }
    public int LeadTimeDays { get; set; }
    public bool IsPreferred { get; set; }
}
