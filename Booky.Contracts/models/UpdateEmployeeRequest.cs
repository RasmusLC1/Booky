namespace Booky.Contracts;

public sealed record UpdateEmployeeRequest(
    string Name,
    string Email,
    string Role
);