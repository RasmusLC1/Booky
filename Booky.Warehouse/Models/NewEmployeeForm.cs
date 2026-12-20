using System.ComponentModel.DataAnnotations;
using Booky.Contracts;

namespace Booky.Warehouse.Models;

public sealed class NewEmployeeForm
{
    [Required] public string Name { get; set; } = "";
    [Required] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "";

    public CreateEmployeeRequest ToRequest() =>
        new(Name, Email, Password, Role);
}