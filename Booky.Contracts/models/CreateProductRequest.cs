namespace Booky.Contracts;

public sealed record CreateProductRequest(
    string Name,
    string Author,
    string Description,
    string Category,
    int PriceInCents,
    string FilePath,
    string ImagePath
);

public sealed record CreatedProductResponse(string Id);