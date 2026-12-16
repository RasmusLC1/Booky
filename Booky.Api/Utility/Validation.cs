using System.Security.Cryptography;
using System.Text;

public class Validation(IConfiguration configuration)
{
    public bool ValidateAPI(HttpContext context)
    {
        var expected = configuration["InternalApiKey"] ?? "";
        var given = context.Request.Headers["X-Internal-Key"].ToString();

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var givenBytes = Encoding.UTF8.GetBytes(given);

        if (expectedBytes.Length == 0 ||
            givenBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(givenBytes, expectedBytes))
        {
            Console.WriteLine($"[Auth Failed] Path: {context.Request.Path} | Given Key Length: {givenBytes.Length}");
            return false;
        }

        return true;
    }

    public bool ValidateWarehouseKey(HttpContext ctx)
    {
        var expectedKey = configuration["WarehouseApiKey"];
        if (string.IsNullOrWhiteSpace(expectedKey))
            return false;

        if (!ctx.Request.Headers.TryGetValue("X-Warehouse-Key", out var providedValues))
            return false;

        var providedKey = providedValues.ToString();
        if (string.IsNullOrEmpty(providedKey))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        var providedBytes = Encoding.UTF8.GetBytes(providedKey);

        return expectedBytes.Length == providedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}

