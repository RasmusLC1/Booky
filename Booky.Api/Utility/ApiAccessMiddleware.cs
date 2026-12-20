namespace Backend.Api.Utility;

public sealed class ApiAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx, ValidateFrontend frontendValidation)
    {
        var path = ctx.Request.Path;

        if (!path.StartsWithSegments("/api"))
        {
            await next(ctx);
            return;
        }

        // Login must be reachable without a token
        if (path.StartsWithSegments("/api/warehouse/auth"))
        {
            await next(ctx);
            return;
        }

        if (path.StartsWithSegments("/api/warehouse"))
        {
            if (ctx.User.Identity?.IsAuthenticated != true)
            {
                await RejectAsync(ctx, StatusCodes.Status401Unauthorized, "Not logged in");
                return;
            }
            if (ctx.User.HasClaim("pwd_change", "true") &&
                !path.StartsWithSegments("/api/warehouse/employees/change-password"))
            {
                await RejectAsync(ctx, StatusCodes.Status403Forbidden, "Password change required");
                return;
            }
        }
        else if (!frontendValidation.ValidateAPI(ctx))
        {
            await RejectAsync(ctx, StatusCodes.Status401Unauthorized, "Not logged in");
            return;
        }

        await next(ctx);
    }

    private static Task RejectAsync(HttpContext ctx, int statusCode, string error)
    {
        ctx.Response.StatusCode = statusCode;
        return ctx.Response.WriteAsJsonAsync(new { error });
    }
}