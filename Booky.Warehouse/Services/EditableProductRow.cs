using Booky.Contracts;

namespace Booky.Warehouse.Models;

public sealed class EditableProductRow
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string Author { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required int PriceInCents { get; set; }
    public string? FilePath { get; set; }
    public string? ImagePath { get; set; }
    public required int Length { get; set; }
    public required bool IsAvailableForPurchase { get; set; }

    public static EditableProductRow FromDto(ProductDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Author = dto.Author,
        Description = dto.Description,
        Category = dto.Category,
        PriceInCents = dto.PriceInCents,
        FilePath = null,
        ImagePath = dto.ImagePath,
        Length = dto.Length,
        IsAvailableForPurchase = dto.IsAvailableForPurchase
    };

    public UpdateProductRequest ToUpdateRequest() => new(
        Name,
        Author,
        Description,
        Category,
        PriceInCents,
        FilePath,
        ImagePath
    );
}