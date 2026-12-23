using Booky.Contracts;

namespace Booky.Warehouse.Services;

public sealed class TokenStore
{
    private string? _accessToken;

    public string? AccessToken
    {
        get => _accessToken;
        set { _accessToken = value; Changed?.Invoke(); }
    }
    public bool MustChangePassword { get; set; }

    public string? Email { get; set; }
    public bool IsLoggedIn => !string.IsNullOrWhiteSpace(_accessToken);
    public event Action? Changed;

    public void Clear()
    {
        Email = null;
        AccessToken = null;
        MustChangePassword = false;
    }
}