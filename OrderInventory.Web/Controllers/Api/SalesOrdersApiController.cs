using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;

namespace OrderInventory.Web.Controllers.Api;

[ApiController]
[Route("api/sales-orders")]
[Authorize]
[Produces("application/json")]
public class SalesOrdersApiController : ControllerBase
{
    private readonly ISalesOrderService _salesOrders;
    public SalesOrdersApiController(ISalesOrderService salesOrders) => _salesOrders = salesOrders;

    /// <summary>Places a sales order via the usp_PlaceSalesOrder stored procedure.</summary>
    [HttpPost]
    public async Task<IActionResult> Place([FromBody] SalesOrderInput input)
    {
        var result = await _salesOrders.PlaceOrderAsync(input, User.FindFirstValue(ClaimTypes.NameIdentifier));
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
