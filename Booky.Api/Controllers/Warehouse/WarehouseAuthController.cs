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
        CancellationToken ct)
    {
        var result = await employees.VerifyLoginAsync(request.Email, request.Password);
        if (!result.Success)
        {
            return Unauthorized(new EmployeeLoginResponse(
                Success: false,
                Field: result.Field,
                Error: result.Error));
        }

        var token = CreateJWTToken.CreateJwt(request.Email.Trim().ToLowerInvariant(), config);
        return Ok(new EmployeeLoginResponse(Success: true, Token: token));
    }
}