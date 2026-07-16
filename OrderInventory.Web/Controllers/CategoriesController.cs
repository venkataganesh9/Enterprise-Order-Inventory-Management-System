using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Domain.Entities;

namespace OrderInventory.Web.Controllers;

[Authorize]
public class CategoriesController : Controller
{
    private readonly IAppDbContext _context;
    public CategoriesController(IAppDbContext context) => _context = context;

    public async Task<IActionResult> Index()
        => View(await _context.Categories.OrderBy(c => c.Name).ToListAsync());

    public IActionResult Create() => View(new Category { IsActive = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,IsActive")] Category model)
    {
        if (!ModelState.IsValid) return View(model);
        _context.Categories.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Category '{model.Name}' created.";
        return RedirectToAction(nameof(Index));
    }
}
