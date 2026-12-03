namespace Zrnko.Orders.Api.Domain;

public static class OrderNumber
{
    public static string Format(int year, long sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        return $"ZR-{year}-{sequence:D6}";
    }
}
