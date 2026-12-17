using Microsoft.AspNetCore.Mvc;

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
        var updated = await products.UpdateAsync(id, req, ct);
        return updated ? NoContent() : NotFound();
    }


}