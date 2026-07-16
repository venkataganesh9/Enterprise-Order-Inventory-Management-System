using System.Security.Claims;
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
public class InventoryController : Controller
{
    private readonly IInventoryService _inventory;
    private readonly IAppDbContext _context;

    public InventoryController(IInventoryService inventory, IAppDbContext context)
    {
        _inventory = inventory;
        _context = context;
    }

    public async Task<IActionResult> Index(int? warehouseId, bool belowReorderOnly = false)
    {
        ViewBag.Warehouses = new SelectList(await _context.Warehouses.OrderBy(w => w.Name).ToListAsync(), "Id", "Name", warehouseId);
        ViewBag.WarehouseId = warehouseId;
        ViewBag.BelowReorderOnly = belowReorderOnly;
        return View(await _inventory.GetStockAsync(warehouseId, belowReorderOnly));
    }

    public async Task<IActionResult> Adjust()
        => View(await PopulateAsync(new AdjustStockViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(AdjustStockViewModel model)
    {
        if (model.QuantityDelta == 0)
            ModelState.AddModelError(nameof(model.QuantityDelta), "Quantity change cannot be zero.");

        if (!ModelState.IsValid) return View(await PopulateAsync(model));

        try
        {
            await _inventory.AdjustStockAsync(
                new StockAdjustmentInput(model.ProductId, model.WarehouseId, model.QuantityDelta, model.Reason, model.Notes),
                User.FindFirstValue(ClaimTypes.NameIdentifier));
            TempData["Success"] = "Stock adjusted and recorded in the movement ledger.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await PopulateAsync(model));
        }
    }

    private async Task<AdjustStockViewModel> PopulateAsync(AdjustStockViewModel vm)
    {
        vm.Products = new SelectList(
            await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Name)
                .Select(p => new { p.Id, Label = p.Sku + " - " + p.Name }).ToListAsync(),
            "Id", "Label", vm.ProductId);
        vm.Warehouses = new SelectList(await _context.Warehouses.OrderBy(w => w.Name).ToListAsync(), "Id", "Name", vm.WarehouseId);
        return vm;
    }
}
