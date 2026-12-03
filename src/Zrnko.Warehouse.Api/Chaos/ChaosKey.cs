using System.Security.Cryptography;
using System.Text;

namespace Zrnko.Warehouse.Api.Chaos;

public static class ChaosKey
{
    public const string HeaderName = "X-Chaos-Key";

    public static bool IsValid(string? configuredKey, string? providedKey) =>
        !string.IsNullOrEmpty(configuredKey)
        && !string.IsNullOrEmpty(providedKey)
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configuredKey), Encoding.UTF8.GetBytes(providedKey));
}
