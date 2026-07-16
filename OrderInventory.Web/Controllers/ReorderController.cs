using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInventory.Application.Services;

namespace OrderInventory.Web.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class ReorderController : Controller
{
    private readonly IReorderService _reorder;
    public ReorderController(IReorderService reorder) => _reorder = reorder;

    public async Task<IActionResult> Index()
        => View(await _reorder.GetOpenAlertsAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate()
    {
        var count = await _reorder.GenerateAlertsAsync();
        TempData["Success"] = count > 0
            ? $"{count} new reorder alert(s) generated via usp_GenerateReorderAlerts."
            : "No new alerts — nothing is at or below its reorder level.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id)
    {
        await _reorder.ResolveAsync(id);
        TempData["Success"] = "Alert marked as resolved.";
        return RedirectToAction(nameof(Index));
    }
}
