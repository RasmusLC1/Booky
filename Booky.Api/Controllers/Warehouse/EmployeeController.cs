using System.Net;
using System.Security.Claims;
using Booky.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static EmployeeService;


[ApiController]
[Route("api/warehouse/employees")]
[Authorize]
public class EmployeesController(EmployeeService employees) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = EmployeeRoles.AdminOrHR)]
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

        // HR can create employees, but only an admin can create another admin
        if (req.Role!.Trim() == EmployeeRoles.Admin && !User.IsInRole(EmployeeRoles.Admin))
            return Forbid();

        var id = await employees.CreateAsync(req, ct);

        return id is null
            ? Conflict(new { error = new { email = "Email is already in use" } })
            : Created($"/api/warehouse/employees/{id}", new { id });
    }

    [HttpPost("{id}/must-reset-password")]
    [Authorize(Roles = EmployeeRoles.AdminOrIT)]
    public async Task<IActionResult> SetMustResetPassword(string id, CancellationToken ct)
    {
        // IT can reset passwords, but not take over an admin account
        var role = await employees.GetRoleAsync(id, ct);
        if (role == EmployeeRoles.Admin && !User.IsInRole(EmployeeRoles.Admin))
            return Forbid();

        var temporary = await employees.ResetPasswordAsync(id, ct);
        return temporary is null
            ? NotFound()
            : Ok(new ResetPasswordResponse(temporary));
    }

    [HttpGet("get-by-email")]
    [Authorize(Roles = EmployeeRoles.AdminOrHROrIT)]
    public async Task<IActionResult> FindByEmail([FromQuery] string? email,
                                                CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { error = "Email is required" });

        var employee = await employees.GetByEmailAsync(email, ct);
        return employee is null ? NotFound() : Ok(employee);
    }
    

    [HttpPost("change-password")]
    [Authorize] // any logged-in employee, and only for their own account
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (email is null){
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(req.NewPassword) || req.NewPassword.Length < 8){
            return BadRequest(new { error = new { newPassword = "Password must be at least 8 characters" } });
        }

        if (req.NewPassword == req.CurrentPassword){
            return BadRequest(new { error = new { newPassword = "Choose a different password" } });
        }

        var status = await employees.ChangePasswordAsync(email, req.CurrentPassword, req.NewPassword, ct);

        return status switch
        {
            ChangePasswordStatus.NotFound => NotFound(),
            ChangePasswordStatus.WrongPassword =>
                BadRequest(new { error = new { currentPassword = "Current password is incorrect" } }),
            _ => NoContent()
        };
    }

    // [HttpDelete("delete-employee")]
    // [Authorize(Roles = EmployeeRoles.AdminOrHR)]
    // public async Task<IActionResult> DeleteEmployee(string id, CancellationToken ct = default)
    // {
    //     var deleted = await employees.DeleteEmployee(id, ct);
    //     return deleted
    //         ? NoContent()
    //         : NotFound();
    // }
}