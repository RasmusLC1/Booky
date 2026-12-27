using System.ComponentModel.DataAnnotations;
using System.Threading.RateLimiting;

public sealed class LoginRateLimiter
{
    private readonly PartitionedRateLimiter<string> _limiter =
        PartitionedRateLimiter.Create<string, string>(email =>
            RateLimitPartition.GetFixedWindowLimiter(email, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5)
            }));

    public bool TryAttempt(string email)
    {
        using var lease = 
            _limiter.AttemptAcquire(CredentialService.NormalizeEmail(email)); // Normalise to prevent bob@email.com and Bob@email.com
        return lease.IsAcquired;
    }
}