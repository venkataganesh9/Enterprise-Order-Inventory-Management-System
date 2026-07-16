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
public class SalesOrdersController : Controller
{
    private readonly ISalesOrderService _salesOrders;
    private readonly IAppDbContext _context;

    public SalesOrdersController(ISalesOrderService salesOrders, IAppDbContext context)
    {
        _salesOrders = salesOrders;
        _context = context;
    }

    public async Task<IActionResult> Index()
        => View(await _context.SalesOrders
            .Include(o => o.Customer).Include(o => o.Warehouse)
            .OrderByDescending(o => o.OrderDate).AsNoTracking().ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.SalesOrders
            .Include(o => o.Customer).Include(o => o.Warehouse)
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    public async Task<IActionResult> Create()
        => View(await BuildFormAsync(new SalesOrderFormViewModel { WarehouseId = await DefaultWarehouseIdAsync() }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SalesOrderFormViewModel model)
    {
        var lines = (model.Lines ?? new())
            .Where(l => l.Quantity > 0)
            .Select(l => new SalesOrderLineInput(l.ProductId, l.Quantity, l.UnitValue))
            .ToList();

        if (lines.Count == 0) ModelState.AddModelError(string.Empty, "Enter a quantity for at least one product.");
        if (model.CustomerId == 0) ModelState.AddModelError(nameof(model.CustomerId), "Select a customer.");
        if (model.WarehouseId == 0) ModelState.AddModelError(nameof(model.WarehouseId), "Select a warehouse.");
        if (!ModelState.IsValid) return View(await BuildFormAsync(model));

        var result = await _salesOrders.PlaceOrderAsync(
            new SalesOrderInput(model.CustomerId, model.WarehouseId, model.Notes, lines),
            User.FindFirstValue(ClaimTypes.NameIdentifier));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The order could not be placed.");
            return View(await BuildFormAsync(model));
        }

        TempData["Success"] = $"Sales order {result.SoNumber} placed — stock decremented in one transaction. Total {result.TotalAmount:C}.";
        return RedirectToAction(nameof(Details), new { id = result.SalesOrderId });
    }

    private async Task<int> DefaultWarehouseIdAsync()
        => (await _context.Warehouses.OrderBy(w => w.Id).FirstOrDefaultAsync())?.Id ?? 0;

    private async Task<SalesOrderFormViewModel> BuildFormAsync(SalesOrderFormViewModel vm)
    {
        vm.Customers = new SelectList(await _context.Customers.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(), "Id", "Name", vm.CustomerId);
        vm.Warehouses = new SelectList(await _context.Warehouses.OrderBy(w => w.Name).ToListAsync(), "Id", "Name", vm.WarehouseId);

        var whId = vm.WarehouseId;
        var products = await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Sku,
                p.Name,
                p.UnitPrice,
                OnHand = p.InventoryItems.Where(i => i.WarehouseId == whId).Select(i => (int?)i.QuantityOnHand).FirstOrDefault() ?? 0
            })
            .ToListAsync();

        var typed = (vm.Lines ?? new()).ToDictionary(l => l.ProductId, l => l);
        vm.Lines = products.Select(p => new OrderLineRow
        {
            ProductId = p.Id,
            Sku = p.Sku,
            ProductName = p.Name,
            Available = p.OnHand,
            DefaultValue = p.UnitPrice,
            Quantity = typed.TryGetValue(p.Id, out var t) ? t.Quantity : 0,
            UnitValue = typed.TryGetValue(p.Id, out var u) && u.UnitValue > 0 ? u.UnitValue : p.UnitPrice
        }).ToList();
        return vm;
    }
}
