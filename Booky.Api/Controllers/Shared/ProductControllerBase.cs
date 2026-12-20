using Microsoft.AspNetCore.Mvc;
using Booky.Contracts;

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
        => Ok(await Products.GetAllAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateProductRequest req, CancellationToken ct = default)
    {
         if (req.PriceInCents < 0)
        {
            return BadRequest(new { error = "Price cannot be negative." });
        }

        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Author)
            || string.IsNullOrWhiteSpace(req.Description) || string.IsNullOrWhiteSpace(req.Category))
        {
            return BadRequest(new { error = "All product fields are required." });
        }

        var id = await Products.CreateAsync(req, ct);
        return CreatedAtAction(nameof(byid), new { id }, new { id });
    }
}