using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Booky.Contracts;

namespace Backend.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public const string ShopAdminPolicy = "ShopAdmin";
    public static IServiceCollection AddBookyDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is missing");
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(
            connectionString,
            sql => sql.EnableRetryOnFailure()));
            
        return services;
    }

    public static IServiceCollection AddBookyServices(this IServiceCollection services)
    {
        services.AddScoped<OrderService>();
        services.AddScoped<UserService>();
        services.AddScoped<ProductService>();
        services.AddScoped<DownloadService>();
        services.AddScoped<PasswordResetService>();
        services.AddScoped<AdminService>();

        services.AddSingleton<ValidateFrontend>();
        services.AddSingleton<CredentialService>();
        services.AddSingleton<LoginRateLimiter>();
        services.AddScoped<EmployeeService>();

        return services;
    }

    public static IServiceCollection AddBookyJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection("Jwt");
        var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");
        var jwtIssuer = jwtSection["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is missing.");
        var jwtAudience = jwtSection["Audience"] ?? throw new InvalidOperationException("Jwt:Audience is missing.");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = jwtAudience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization(options =>
            options.AddPolicy(ShopAdminPolicy, policy => policy
                .RequireRole(EmployeeRoles.Admin)
                .RequireAssertion(ctx => !ctx.User.HasClaim("pwd_change", "true"))));
        return services;
    }
}