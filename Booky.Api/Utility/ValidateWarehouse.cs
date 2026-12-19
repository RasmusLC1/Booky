using System.Security.Cryptography;
using System.Text;

namespace Backend.Api.Utility;

public sealed class ValidateWarehouse(IConfiguration configuration)
{
    private const string HeaderName = "X-Warehouse-Key"; // adjust to your actual header

    public bool ValidateAPI(HttpContext context)
    {
        var expected = configuration["WarehouseApiKey"] ?? ""; // adjust to your config key
        var given = context.Request.Headers[HeaderName].ToString();

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var givenBytes = Encoding.UTF8.GetBytes(given);

        if (expectedBytes.Length == 0 ||
            givenBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(givenBytes, expectedBytes))
        {
            Console.WriteLine($"[Warehouse Auth Failed] Path: {context.Request.Path} | Given Key Length: {givenBytes.Length}");
            return false;
        }

        return true;
    }
}