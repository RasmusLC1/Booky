namespace Backend.Api.Utility;

public sealed class ApiAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext ctx,
        ValidateFrontend frontendValidation,
        ValidateWarehouse warehouseValidation)
    {
        Console.WriteLine("LoginAsync called");
        System.Console.WriteLine(ctx.Request.Path);
        if (!ctx.Request.Path.StartsWithSegments("/api"))
        {
            await next(ctx);
            return;
        }
        if (ctx.Request.Path.StartsWithSegments("/api/warehouse"))
        {
            // Login and any future auth endpoints must be reachable without a prior token/key
            if (ctx.Request.Path.StartsWithSegments("/api/warehouse/auth"))
            {
                await next(ctx);
                return;
            }

            // Accept a valid JWT Bearer token (if UseAuthentication ran before this middleware),
            // or fall back to the warehouse API key check during transition.
            var hasBearerAuth = ctx.User.Identity?.IsAuthenticated == true;
            if (!hasBearerAuth && !warehouseValidation.ValidateAPI(ctx))
            {
                await RejectAsync(ctx, StatusCodes.Status401Unauthorized, "Invalid warehouse credentials");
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