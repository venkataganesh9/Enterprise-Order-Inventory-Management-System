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

[Authorize(Roles = "Admin,Manager")]
public class PurchaseOrdersController : Controller
{
    private readonly IPurchaseOrderService _purchaseOrders;
    private readonly IAppDbContext _context;

    public PurchaseOrdersController(IPurchaseOrderService purchaseOrders, IAppDbContext context)
    {
        _purchaseOrders = purchaseOrders;
        _context = context;
    }

    public async Task<IActionResult> Index()
        => View(await _context.PurchaseOrders
            .Include(o => o.Supplier).Include(o => o.Warehouse)
            .OrderByDescending(o => o.OrderDate).AsNoTracking().ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var po = await _context.PurchaseOrders
            .Include(o => o.Supplier).Include(o => o.Warehouse)
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        return po is null ? NotFound() : View(po);
    }

    public async Task<IActionResult> Create()
        => View(await BuildFormAsync(new PurchaseOrderFormViewModel { WarehouseId = await DefaultWarehouseIdAsync() }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseOrderFormViewModel model)
    {
        var lines = (model.Lines ?? new())
            .Where(l => l.Quantity > 0)
            .Select(l => new PurchaseOrderLineInput(l.ProductId, l.Quantity, l.UnitValue))
            .ToList();

        if (lines.Count == 0) ModelState.AddModelError(string.Empty, "Enter a quantity for at least one product.");
        if (model.SupplierId == 0) ModelState.AddModelError(nameof(model.SupplierId), "Select a supplier.");
        if (model.WarehouseId == 0) ModelState.AddModelError(nameof(model.WarehouseId), "Select a warehouse.");
        if (!ModelState.IsValid) return View(await BuildFormAsync(model));

        var id = await _purchaseOrders.CreateAsync(
            new PurchaseOrderInput(model.SupplierId, model.WarehouseId, model.ExpectedDate, model.Notes, lines),
            User.FindFirstValue(ClaimTypes.NameIdentifier));

        TempData["Success"] = "Purchase order created. Receive goods against it to increase stock.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Receive(int id)
    {
        var po = await _context.PurchaseOrders
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (po is null) return NotFound();

        var vm = new ReceiveGoodsViewModel
        {
            PurchaseOrderId = po.Id,
            PoNumber = po.PoNumber,
            Lines = po.Lines.Select(l => new ReceiveLineRow
            {
                PurchaseOrderLineId = l.Id,
                ProductId = l.ProductId,
                ProductName = l.Product.Name,
                Ordered = l.Quantity,
                AlreadyReceived = l.QuantityReceived,
                Outstanding = l.Quantity - l.QuantityReceived,
                ReceiveNow = l.Quantity - l.QuantityReceived
            }).ToList()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(ReceiveGoodsViewModel model)
    {
        var lines = (model.Lines ?? new())
            .Where(l => l.ReceiveNow > 0)
            .Select(l => new ReceiveLineInput(l.PurchaseOrderLineId, l.ProductId, l.ReceiveNow))
            .ToList();

        if (lines.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Enter a quantity to receive on at least one line.");
            return View(model);
        }

        var result = await _purchaseOrders.ReceiveGoodsAsync(
            new ReceiveGoodsInput(model.PurchaseOrderId, lines),
            User.FindFirstValue(ClaimTypes.NameIdentifier));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Receiving failed.");
            return View(model);
        }

        TempData["Success"] = $"Goods received ({result.GrnNumber}) — stock increased in one transaction.";
        return RedirectToAction(nameof(Details), new { id = model.PurchaseOrderId });
    }

    private async Task<int> DefaultWarehouseIdAsync()
        => (await _context.Warehouses.OrderBy(w => w.Id).FirstOrDefaultAsync())?.Id ?? 0;

    private async Task<PurchaseOrderFormViewModel> BuildFormAsync(PurchaseOrderFormViewModel vm)
    {
        vm.Suppliers = new SelectList(await _context.Suppliers.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync(), "Id", "Name", vm.SupplierId);
        vm.Warehouses = new SelectList(await _context.Warehouses.OrderBy(w => w.Name).ToListAsync(), "Id", "Name", vm.WarehouseId);

        var products = await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Sku, p.Name, p.UnitCost })
            .ToListAsync();

        var typed = (vm.Lines ?? new()).ToDictionary(l => l.ProductId, l => l);
        vm.Lines = products.Select(p => new OrderLineRow
        {
            ProductId = p.Id,
            Sku = p.Sku,
            ProductName = p.Name,
            DefaultValue = p.UnitCost,
            Quantity = typed.TryGetValue(p.Id, out var t) ? t.Quantity : 0,
            UnitValue = typed.TryGetValue(p.Id, out var u) && u.UnitValue > 0 ? u.UnitValue : p.UnitCost
        }).ToList();
        return vm;
    }
}
