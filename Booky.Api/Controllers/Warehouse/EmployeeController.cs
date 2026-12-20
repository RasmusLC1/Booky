using System.Net;
using Booky.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


[ApiController]
[Route("api/warehouse/employees")]
[Authorize(Roles = "Admin")]
public class EmployeesController(EmployeeService employees, PasswordResetService passwordReset) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest req, CancellationToken ct)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(req.Name))
            errors["name"] = "Name is required";
        
        if (string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'))
            errors["email"] = "A valid email is required";
        
        if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 8)
            errors["password"] = "Password must be at least 8 characters";
            
        if (req.Role is null || !EmployeeRoles.All.Contains(req.Role.Trim()))
            errors["role"] = "Unknown role";

        if (errors.Count > 0)
            return BadRequest(new { error = errors });

        var id = await employees.CreateAsync(req, ct);

        return id is null
            ? Conflict(new { error = new { email = "Email is already in use" } })
            : Created($"/api/warehouse/employees/{id}", new { id });
    }

    // [HttpPost("reset-password")]
    // public async Task<IActionResult> ResetPassword(ResetPasswordRequest req, CancellationToken ct)
    // {
    //     if (string.IsNullOrWhiteSpace(req.Token) || string.IsNullOrEmpty(req.NewPassword)
    //         || req.NewPassword.Length < 8)
    //     {
    //         return BadRequest(new { error = new { token = "Token and password (min 8 chars) are required" } });
    //     }

    //     var result = await passwordReset.ResetPasswordAsync(req.Token, req.NewPassword, ct);
    //     return result.Success
    //         ? Ok(new { success = true, message = "Your password has been reset successfully!" })
    //         : BadRequest(new { error = result.Errors });
    // }

    // [HttpGet("find-by-email")]
    // public async Task<IActionResult> FindByEmail([FromQuery] string? email, CancellationToken ct = default)
    // {
    //     if (string.IsNullOrWhiteSpace(email))
    //         return BadRequest(new { error = "Email is required" });

    //     var employee = await employees.GetByEmailAsync(email, ct);
    //     return employee is null ? NotFound() : Ok(employee);
    // }

    // [HttpDelete("delete-employee")]
    // public async Task<IActionResult> DeleteEmployee(string id, CancellationToken ct = default)
    // {
    //     var deleted = await employees.DeleteEmployee(id, ct);
    //     return deleted
    //         ? NoContent()
    //         : NotFound();
    // }
}