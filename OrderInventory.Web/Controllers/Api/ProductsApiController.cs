using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderInventory.Application.DTOs;
using OrderInventory.Application.Services;

namespace OrderInventory.Web.Controllers.Api;

[ApiController]
[Route("api/products")]
[Authorize]
[Produces("application/json")]
public class ProductsApiController : ControllerBase
{
    private readonly IProductService _products;
    public ProductsApiController(IProductService products) => _products = products;

    [HttpGet]
    public async Task<ActionResult<List<ProductListItem>>> Get([FromQuery] bool includeInactive = false)
        => Ok(await _products.GetAllAsync(includeInactive));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var p = await _products.GetByIdAsync(id);
        if (p is null) return NotFound();
        return Ok(new
        {
            p.Id, p.Sku, p.Name, p.Description,
            Category = p.Category?.Name, Unit = p.UnitOfMeasure?.Code,
            p.UnitPrice, p.UnitCost, p.ReorderLevel, p.ReorderQuantity, p.IsActive
        });
    }
}
