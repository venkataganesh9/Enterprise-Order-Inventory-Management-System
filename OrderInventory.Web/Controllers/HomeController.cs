using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Application.Services;
using OrderInventory.Domain.Enums;
using OrderInventory.Web.Models;

namespace OrderInventory.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IAppDbContext _context;
    private readonly IInventoryService _inventory;

    public HomeController(IAppDbContext context, IInventoryService inventory)
    {
        _context = context;
        _inventory = inventory;
    }

    public async Task<IActionResult> Index()
    {
        var lowStock = await _inventory.GetStockAsync(belowReorderOnly: true);

        var vm = new DashboardViewModel
        {
            ProductCount = await _context.Products.CountAsync(p => p.IsActive),
            LowStockCount = lowStock.Count,
            OpenPurchaseOrders = await _context.PurchaseOrders
                .CountAsync(p => p.Status != PurchaseOrderStatus.Received && p.Status != PurchaseOrderStatus.Cancelled),
            OpenReorderAlerts = await _context.ReorderAlerts.CountAsync(a => !a.IsResolved),
            TotalStockValue = await _context.InventoryItems
                .SumAsync(i => (decimal?)(i.QuantityOnHand * i.Product.UnitCost)) ?? 0m,
            LowStockItems = lowStock
        };
        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
