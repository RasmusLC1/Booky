namespace Booky.Contracts;
public record LoginRequest(string? Email, string? Password);
public record EnsureUserRequest(string? Email, string? Name);
public record ResetPasswordRequest(string? Token, string? NewPassword);
public record RegisterRequest(string? Email, string? Username, string? Password);