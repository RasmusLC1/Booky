using Backend.Api.Utility;

namespace Backend.Api.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication UseBookyPipeline(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseMiddleware<ApiAccessMiddleware>();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}