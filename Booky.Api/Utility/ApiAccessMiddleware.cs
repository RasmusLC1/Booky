using System.Security.Cryptography;
using System.Text;

namespace Backend.Api.Utility;

public sealed class ApiAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx, Validation validation, IConfiguration config)
    {
        if (!ctx.Request.Path.StartsWithSegments("/api"))
        {
            await next(ctx);
            return;
        }

        if (ctx.Request.Path.StartsWithSegments("/api/warehouse"))
        {
            if (!await ValidateWarehouseAsync(ctx, config))
                return;
        }
        else if (!validation.ValidateAPI(ctx))
        {
            await RejectFrontendAsync(ctx);
            return;
        }

        await next(ctx);
    }

    private static async Task<bool> ValidateWarehouseAsync(HttpContext ctx, IConfiguration config)
    {

        if (IsValidKey(ctx, config["WarehouseApiKey"], "X-Warehouse-Key"))
            return true;

        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new { error = "Unauthorized warehouse access" });
        return false;
    }

    private static async Task RejectFrontendAsync(HttpContext ctx)
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new { error = "Not logged in" });
    }

    private static bool IsValidKey(HttpContext ctx, string? expectedKey, string headerName)
    {
        if (string.IsNullOrWhiteSpace(expectedKey))
            return false;

        if (!ctx.Request.Headers.TryGetValue(headerName, out var providedValues))
            return false;

        var providedKey = providedValues.ToString();
        if (string.IsNullOrEmpty(providedKey))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        var providedBytes = Encoding.UTF8.GetBytes(providedKey);

        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}