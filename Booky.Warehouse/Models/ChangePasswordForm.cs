using System.ComponentModel.DataAnnotations;
using Booky.Contracts;

namespace Booky.Warehouse.Models;

public sealed class ChangePasswordForm
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required, MinLength(8)] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";

    public ChangePasswordRequest ToRequest() => new(CurrentPassword, NewPassword);
}