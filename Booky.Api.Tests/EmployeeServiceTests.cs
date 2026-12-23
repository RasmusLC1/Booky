using Booky.Contracts;

public class EmployeeServiceTests
{
    private static EmployeeService Create(TestDb db) => new(db.Context, new CredentialService());

    private static CreateEmployeeRequest Request(string role = EmployeeRoles.Sales) =>
        new("Employee", "Employee@Example.com", "first-password", role);

    [Fact]
    public async Task NewEmployee_MustChangePassword()
    {
        using var db = new TestDb();
        var sut = Create(db);
        await sut.CreateAsync(Request());

        var employee = await sut.GetEmployeeByEmail("employee@example.com");

        Assert.True(employee!.MustChangePassword);
    }

    [Fact]
    public async Task ChangePassword_ClearsMustChangePassword_AndNewPasswordWorks()
    {
        using var db = new TestDb();
        var sut = Create(db);
        await sut.CreateAsync(Request());

        var status = await sut.ChangePasswordAsync("employee@example.com", "first-password", "second-password");

        Assert.Equal(EmployeeService.ChangePasswordStatus.Ok, status);
        Assert.False((await sut.GetEmployeeByEmail("employee@example.com"))!.MustChangePassword);
        Assert.True((await sut.VerifyLoginAsync("employee@example.com", "second-password")).Success);
        Assert.False((await sut.VerifyLoginAsync("employee@example.com", "first-password")).Success);
    }

    [Fact]
    public async Task ResetPassword_IssuesTemporaryPassword_AndRequiresChange()
    {
        using var db = new TestDb();
        var sut = Create(db);
        var id = await sut.CreateAsync(Request());
        await sut.ChangePasswordAsync("employee@example.com", "first-password", "second-password");

        var temporary = await sut.ResetPasswordAsync(id!);

        Assert.True((await sut.VerifyLoginAsync("employee@example.com", temporary!)).Success);
        Assert.True((await sut.GetEmployeeByEmail("employee@example.com"))!.MustChangePassword);
    }
}
