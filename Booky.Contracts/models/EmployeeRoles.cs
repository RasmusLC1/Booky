namespace Booky.Contracts;

public static class EmployeeRoles
{
    public const string Admin = "Admin";
    public const string Sales = "Sales";
    public const string CustomerSupport = "Customer support";
    public const string IT = "IT";
    public const string Finance = "Finance";
    public const string HR = "HR";

    public static readonly IReadOnlyList<string> All =
        [Admin, Sales, CustomerSupport, IT, Finance, HR];

    // Attribute arguments must be compile-time constants, so this is a const string, not a list
    public const string AnyCsv =
        Admin + "," + Sales + "," + CustomerSupport + "," + IT + "," + Finance + "," + HR;
}