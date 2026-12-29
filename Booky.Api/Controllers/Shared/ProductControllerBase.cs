using Microsoft.AspNetCore.Mvc;
using Booky.Contracts;
using Backend.Api.Extensions;
using Microsoft.AspNetCore.Authorization;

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

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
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

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        UpdateProductRequest req,
        CancellationToken ct = default)
    {
        var validationResult = ValidateInput(req, id);
        if (validationResult is not null)
        {
            var message = validationResult is BadRequestObjectResult badReq
                ? badReq.Value?.ToString()
                : validationResult.ToString();

            Console.WriteLine($"Validation failed: {message}");
            return validationResult;
        }

        var updated = await Products.UpdateAsync(id, req, ct);
        return updated ? NoContent() : NotFound();
    }

    private IActionResult? ValidateInput(UpdateProductRequest req, string id)
    {
        if (ValidateString(id))
            return BadRequest("Product ID is required.");

        if (ValidateString(req.Name) ||
            ValidateString(req.Author) ||
            ValidateString(req.Category))
        {
            return BadRequest("Name, Author, and Category are required.");
        }

        if (!IsValidPrice(req.PriceInCents))
        {
            return BadRequest("Price cannot be negative.");
        }

        return null;
    }

    private static bool IsValidPrice(int price) => price >= 0;

    private static bool ValidateString(string? value) => string.IsNullOrWhiteSpace(value);
}
