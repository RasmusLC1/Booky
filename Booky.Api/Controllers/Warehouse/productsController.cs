using Microsoft.AspNetCore.Mvc;
using Booky.Contracts;

[ApiController]
[Route("api/warehouse/products")]
public class WarehouseProductsController(ProductService products) : ProductControllerBase(products)
{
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

        var updated = await products.UpdateAsync(id, req, ct);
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