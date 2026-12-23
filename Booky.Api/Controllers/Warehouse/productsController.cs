using Microsoft.AspNetCore.Mvc;
using Booky.Contracts;

[ApiController]
[Route("api/warehouse/products")]
public class WarehouseProductsController(ProductService products) : ProductControllerBase(products)
{
}
