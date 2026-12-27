using Booky.Contracts;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/warehouse/auth")]
public sealed class WarehouseAuthController(
    EmployeeService employees,
    IConfiguration config) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<EmployeeLoginResponse>> Login(
        EmployeeLoginRequest request,
        LoginRateLimiter loginRateLimiter,
        CancellationToken ct)
    {
        if (!loginRateLimiter.TryAttempt(request.Email))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new EmployeeLoginResponse(
                Success: false,
                Error: "Too many login attempts. Try again in a few minutes."));
        }

        var result = await employees.VerifyLoginAsync(request.Email, request.Password);
        if (!result.Success)
        {
            return Unauthorized(new EmployeeLoginResponse(
                Success: false,
                Field: result.Field,
                Error: result.Error));
        }


        var employee = await employees.GetEmployeeByEmail(request.Email, ct);

        if (employee is null)
        {
            return Unauthorized(new EmployeeLoginResponse(
                Success: false,
                Field: result.Field,
                Error: result.Error));
        }

        var token = CreateJWTToken.CreateJwt(employee.Email.Trim().ToLowerInvariant(), employee.Role, config, employee.MustChangePassword);
        return Ok(new EmployeeLoginResponse(Success: true, Token: token, MustChangePassword: employee.MustChangePassword));
    }
}