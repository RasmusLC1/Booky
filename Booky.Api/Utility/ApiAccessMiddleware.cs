namespace Backend.Api.Utility;

public sealed class ApiAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx,
                                  ValidateFrontend frontendValidation,
                                  ValidateWarehouse warehouseValidation)
    {
        if (!ctx.Request.Path.StartsWithSegments("/api")) // Ensure the ctx starts with "/api"
        {
            await next(ctx);
            return;
        }

        if (ctx.Request.Path.StartsWithSegments("/api/warehouse")) // Validate the warehouse
        {
            if (!warehouseValidation.ValidateAPI(ctx))
            {   
                await RejectAsync(ctx, StatusCodes.Status401Unauthorized, "Invalid warehouse credentials");
                return;
            }
        }

        else if (!frontendValidation.ValidateAPI(ctx)) // Validate the frontend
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