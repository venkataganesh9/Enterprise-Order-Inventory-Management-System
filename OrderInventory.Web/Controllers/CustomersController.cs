using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Web.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly IAppDbContext _context;
    public CustomersController(IAppDbContext context) => _context = context;

    public async Task<IActionResult> Index()
        => View(await _context.Customers.OrderBy(c => c.Name).ToListAsync());

    public IActionResult Create() => View(new Customer { IsActive = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,ContactName,Email,Phone,Address,IsActive")] Customer model)
    {
        if (!ModelState.IsValid) return View(model);
        _context.Customers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Customer '{model.Name}' created.";
        return RedirectToAction(nameof(Index));
    }
}
