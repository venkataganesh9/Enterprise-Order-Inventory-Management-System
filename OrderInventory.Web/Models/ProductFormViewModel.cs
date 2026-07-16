using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OrderInventory.Web.Models;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(64)]
    public string Sku { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
    public int CategoryId { get; set; }

    [Display(Name = "Unit of measure")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a unit.")]
    public int UnitOfMeasureId { get; set; }

    [Display(Name = "Unit price"), Range(0, 1000000)]
    public decimal UnitPrice { get; set; }

    [Display(Name = "Unit cost"), Range(0, 1000000)]
    public decimal UnitCost { get; set; }

    [Display(Name = "Reorder level"), Range(0, 1000000)]
    public int ReorderLevel { get; set; }

    [Display(Name = "Reorder quantity"), Range(0, 1000000)]
    public int ReorderQuantity { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public SelectList? Categories { get; set; }
    public SelectList? Units { get; set; }
}
