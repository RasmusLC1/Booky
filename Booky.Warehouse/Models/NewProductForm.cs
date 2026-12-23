using System.ComponentModel.DataAnnotations;
using Booky.Contracts;

namespace Booky.Warehouse.Models;

public sealed class NewProductForm
{
    [Required] public string Name { get; set; } = "";
    [Required] public string Author { get; set; } = "";
    [Required] public string Category { get; set; } = "";
    [Required] public string Description { get; set; } = "";
    [Range(0, int.MaxValue)] public int PriceInCents { get; set; }
    [Required, Url] public string FilePath { get; set; } = "";
    [Required, Url] public string ImagePath { get; set; } = "";

    public CreateProductRequest ToRequest() =>
        new(Name, Author, Description, Category, PriceInCents, FilePath, ImagePath);
}