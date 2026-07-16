using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OrderInventory.Web.Models;

public class AdjustStockViewModel
{
    [Display(Name = "Product")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a product.")]
    public int ProductId { get; set; }

    [Display(Name = "Warehouse")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a warehouse.")]
    public int WarehouseId { get; set; }

    [Display(Name = "Quantity change (+/-)")]
    [Required]
    public int QuantityDelta { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public SelectList? Products { get; set; }
    public SelectList? Warehouses { get; set; }
}
