namespace Booky.Contracts;

public sealed record UpdateProductRequest(
    string Name,
    string Author,
    string Description,
    string Category,
    int PriceInCents,
    string? FilePath,
    string? ImagePath
);