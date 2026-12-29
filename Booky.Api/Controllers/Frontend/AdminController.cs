using Microsoft.AspNetCore.Mvc;
using Booky.Contracts;
using Backend.Api.Extensions;
using Microsoft.AspNetCore.Authorization;


[ApiController]
[Authorize(Policy = ServiceCollectionExtensions.ShopAdminPolicy)]
[Route("api/admin")]
public class AdminController(AdminService adminService,
                            EmployeeService employees,
                            IConfiguration config) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct = default)
    {
        var stats = await adminService.GetDashboardStatsAsync(ct);
        return Ok(stats);
    }

    [HttpDelete("orders/{id}")]
    public async Task<IActionResult> DeleteOrder(string id, CancellationToken ct = default)
    {
        var deleted = await adminService.DeleteOrderAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders(CancellationToken ct = default)
    {
        var orders = await adminService.GetOrdersAsync(ct);
        return Ok(orders);
    }

    [HttpGet("products")]
    public async Task<IActionResult> Products(CancellationToken ct = default)
    {
        var items = await adminService.GetAdminProductsAsync(ct);
        return Ok(items);
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken ct = default)
    {
        var users = await adminService.GetAdminUsersAsync(ct);
        return Ok(users);
    }

    [AllowAnonymous]
    [HttpPost("verify-login")]
    public async Task<IActionResult> VerifyLogin(EmployeeLoginRequest req,
                                                LoginRateLimiter loginRateLimiter,
                                                    CancellationToken ct)
    {
        if (!loginRateLimiter.TryAttempt(req.Email))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new EmployeeLoginResponse(
                Success: false,
                Error: "Too many login attempts. Try again in a few minutes."));
        }

        var result = await employees.VerifyLoginAsync(req.Email, req.Password);

        if (!result.Success)
        {
            return Unauthorized(new EmployeeLoginResponse(
                Success: false,
                Field: result.Field,
                Error: result.Error));
        }

        var employee = await employees.GetEmployeeByEmail(req.Email, ct);

        if (employee is null || employee.Role != EmployeeRoles.Admin)
        {
            return Unauthorized(new EmployeeLoginResponse(
                Success: false,
                Field: "password",
                Error: "Wrong email or password"));
        }
        var token = CreateJWTToken.CreateJwt(
                                        employee.Email.Trim().ToLowerInvariant(),
                                        employee.Role, config,
                                        employee.MustChangePassword);

        return Ok(new EmployeeLoginResponse(Success: true, Token: token, MustChangePassword: employee.MustChangePassword));

    }

    [HttpGet("me")]
    public IActionResult Me() => NoContent();
}