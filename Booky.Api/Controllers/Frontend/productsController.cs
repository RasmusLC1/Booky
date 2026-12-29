using Microsoft.AspNetCore.Mvc;
using Backend.Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Booky.Contracts;

[ApiController]
[Route("api/products")]
public class FrontendProductsController(ProductService products) : ProductControllerBase(products)
{
    public record SetAvailabilityRequest(bool IsAvailableForPurchase);


    [HttpGet("popular")]
    public async Task<IActionResult> Popular([FromQuery] int take = 3, CancellationToken ct = default)
        => Ok(await Products.GetPopularAsync(take, ct));

    [HttpGet("newest")]
    public async Task<IActionResult> Newest([FromQuery] int take = 3, CancellationToken ct = default)
        => Ok(await Products.GetNewestAsync(take, ct));

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(string id, CancellationToken ct = default)
    {
        var file = await Products.GetDownloadAsync(id, ct);
        return file is null ? NotFound() : File(file.Bytes, file.ContentType, file.FileName);
    }


    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    [HttpPatch("{id}/availability")]
    public async Task<IActionResult> SetAvailability(
        string id,
        SetAvailabilityRequest req,
        CancellationToken ct = default)
    {
        var updated = await Products.SetAvailabilityAsync(id, req.IsAvailableForPurchase, ct);
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct = default)
    {
        var deleted = await Products.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    public override Task<IActionResult> Create(CreateProductRequest req, CancellationToken ct = default)
        => base.Create(req, ct);

    [Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
    public override Task<IActionResult> Update(string id, UpdateProductRequest req, CancellationToken ct = default)
        => base.Update(id, req, ct);
}