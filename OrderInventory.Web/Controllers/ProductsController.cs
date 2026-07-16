using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;
using OrderInventory.Web.Models;

namespace OrderInventory.Web.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly IProductService _products;
    private readonly IAppDbContext _context;

    public ProductsController(IProductService products, IAppDbContext context)
    {
        _products = products;
        _context = context;
    }

    public async Task<IActionResult> Index(bool includeInactive = false)
    {
        ViewBag.IncludeInactive = includeInactive;
        return View(await _products.GetAllAsync(includeInactive));
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _products.GetByIdAsync(id);
        return product is null ? NotFound() : View(product);
    }

    public async Task<IActionResult> Create()
        => View(await PopulateAsync(new ProductFormViewModel { IsActive = true }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (!ModelState.IsValid) return View(await PopulateAsync(model));
        await _products.CreateAsync(ToInput(model));
        TempData["Success"] = $"Product '{model.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var p = await _products.GetByIdAsync(id);
        if (p is null) return NotFound();

        var vm = new ProductFormViewModel
        {
            Id = p.Id,
            Sku = p.Sku,
            Name = p.Name,
            Description = p.Description,
            CategoryId = p.CategoryId,
            UnitOfMeasureId = p.UnitOfMeasureId,
            UnitPrice = p.UnitPrice,
            UnitCost = p.UnitCost,
            ReorderLevel = p.ReorderLevel,
            ReorderQuantity = p.ReorderQuantity,
            IsActive = p.IsActive
        };
        return View(await PopulateAsync(vm));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (!ModelState.IsValid) return View(await PopulateAsync(model));
        if (!await _products.UpdateAsync(id, ToInput(model))) return NotFound();
        TempData["Success"] = $"Product '{model.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        await _products.ToggleActiveAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private static ProductInput ToInput(ProductFormViewModel m)
        => new(m.Sku, m.Name, m.Description, m.CategoryId, m.UnitOfMeasureId,
               m.UnitPrice, m.UnitCost, m.ReorderLevel, m.ReorderQuantity, m.IsActive);

    private async Task<ProductFormViewModel> PopulateAsync(ProductFormViewModel vm)
    {
        vm.Categories = new SelectList(await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", vm.CategoryId);
        vm.Units = new SelectList(await _context.UnitsOfMeasure.OrderBy(u => u.Code).ToListAsync(), "Id", "Name", vm.UnitOfMeasureId);
        return vm;
    }
}
