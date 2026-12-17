using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/warehouse/products")]
public class WarehouseProductsController(ProductService products) : ProductControllerBase(products)
{

}