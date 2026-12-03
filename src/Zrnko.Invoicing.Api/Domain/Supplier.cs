namespace Zrnko.Invoicing.Api.Domain;

public sealed record Supplier(
    string Name,
    string Street,
    string City,
    string CompanyId,
    string TaxId,
    string VatId,
    string Iban,
    string Registration)
{
    public static Supplier Zrnko { get; } = new(
        "Zrnko s. r. o.",
        "Kávová 12",
        "010 01 Žilina",
        "54 123 456",
        "2121234567",
        "SK2121234567",
        "SK00 0000 0000 0000 0000 0000",
        "Zapísaná v Obchodnom registri Okresného súdu Žilina, oddiel Sro, vložka č. 00000/L");
}
