using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInventory.Application.Services;

namespace OrderInventory.Web.Controllers.Api;

[ApiController]
[Route("api/reorder")]
[Authorize(Roles = "Admin,Manager")]
[Produces("application/json")]
public class ReorderApiController : ControllerBase
{
    private readonly IReorderService _reorder;
    public ReorderApiController(IReorderService reorder) => _reorder = reorder;

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts()
    {
        var alerts = await _reorder.GetOpenAlertsAsync();
        return Ok(alerts.Select(a => new
        {
            a.Id,
            Product = a.Product?.Name,
            Warehouse = a.Warehouse?.Name,
            a.QuantityOnHand,
            a.ReorderLevel,
            a.SuggestedQuantity,
            a.AlertDate
        }));
    }

    /// <summary>Runs usp_GenerateReorderAlerts and returns the number of new alerts.</summary>
    [HttpPost("generate")]
    public async Task<IActionResult> Generate()
        => Ok(new { newAlerts = await _reorder.GenerateAlertsAsync() });
}
