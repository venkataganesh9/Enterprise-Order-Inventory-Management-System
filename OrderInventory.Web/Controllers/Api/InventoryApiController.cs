using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;

namespace OrderInventory.Web.Controllers.Api;

[ApiController]
[Route("api/inventory")]
[Authorize]
[Produces("application/json")]
public class InventoryApiController : ControllerBase
{
    private readonly IInventoryService _inventory;
    public InventoryApiController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet]
    public async Task<ActionResult<List<InventoryItemDto>>> Get([FromQuery] int? warehouseId, [FromQuery] bool belowReorderOnly = false)
        => Ok(await _inventory.GetStockAsync(warehouseId, belowReorderOnly));

    [HttpPost("adjust")]
    public async Task<IActionResult> Adjust([FromBody] StockAdjustmentInput input)
    {
        try
        {
            await _inventory.AdjustStockAsync(input, User.FindFirstValue(ClaimTypes.NameIdentifier));
            return Ok(new { message = "Stock adjusted." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
