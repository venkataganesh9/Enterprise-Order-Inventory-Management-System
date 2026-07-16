using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Web.Controllers;

[Authorize]
public class SuppliersController : Controller
{
    private readonly IAppDbContext _context;
    public SuppliersController(IAppDbContext context) => _context = context;

    public async Task<IActionResult> Index()
        => View(await _context.Suppliers.OrderBy(s => s.Name).ToListAsync());

    public IActionResult Create() => View(new Supplier { IsActive = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,ContactName,Email,Phone,Address,IsActive")] Supplier model)
    {
        if (!ModelState.IsValid) return View(model);
        _context.Suppliers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Supplier '{model.Name}' created.";
        return RedirectToAction(nameof(Index));
    }
}
