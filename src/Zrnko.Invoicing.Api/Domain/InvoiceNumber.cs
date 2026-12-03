namespace Zrnko.Invoicing.Api.Domain;

public static class InvoiceNumber
{
    public static string Format(int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        return $"FA-{year}-{sequence:D5}";
    }

    public static string VariableSymbol(string invoiceNumber) =>
        new(invoiceNumber.Where(char.IsAsciiDigit).ToArray());
}
