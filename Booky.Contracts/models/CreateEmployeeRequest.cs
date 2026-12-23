namespace Booky.Contracts;

public sealed record CreateEmployeeRequest(
    string Name,
    string Email,
    string Password,
    string Role
);

public sealed record CreatedEmployeeResponse(string Id);