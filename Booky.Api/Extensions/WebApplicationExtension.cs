using Backend.Api.Utility;

namespace Backend.Api.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication UseBookyPipeline(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<ApiAccessMiddleware>();
        app.MapControllers();

        return app;
    }
}