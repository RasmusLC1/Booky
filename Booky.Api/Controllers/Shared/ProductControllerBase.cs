using Microsoft.AspNetCore.Mvc;

[ApiController]
public abstract class ProductControllerBase(ProductService products) : ControllerBase
{
    protected ProductService Products { get; } = products;

    [HttpGet("byname")]
    public async Task<IActionResult> ByName([FromQuery] string name, CancellationToken ct = default)
    {
        var product = await Products.GetByNameAsync(name, ct);
        return product is null
            ? NotFound(new { error = "Product not found" })
            : Ok(product);
    }

    [HttpGet("byid")]
    public async Task<IActionResult> byid([FromQuery] string id, CancellationToken ct = default)
    {
        var product = await Products.GetByIdAsync(id, ct);
        if (product is null)
            return NotFound();

        return Ok(product);
    }

    [HttpGet("all")]
    public async Task<IActionResult> All(CancellationToken ct = default)
        => Ok(await products.GetAllAsync(ct));
}