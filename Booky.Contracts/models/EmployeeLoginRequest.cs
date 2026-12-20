namespace Booky.Contracts;

public sealed record EmployeeLoginRequest(string Email, string Password);

public sealed record EmployeeLoginResponse(
    bool Success,
    string? Token = null,
    string? Field = null,
    string? Error = null,
    bool MustChangePassword = false);