using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Zrnko.Orders.Api.Features.PlaceOrder;

public sealed record AddressRequest(string? Street, string? City, string? Zip);

public sealed record OrderLineRequest(Guid ProductId, int Quantity);

public sealed partial record PlaceOrderRequest(
    string? CustomerEmail,
    string? CustomerName,
    AddressRequest? Address,
    IReadOnlyList<OrderLineRequest>? Lines)
{
    public const int MaxLines = 20;
    public const int MaxQuantity = 10;

    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (!IsValidEmail(CustomerEmail))
        {
            errors["customerEmail"] = ["Zadajte platnú e-mailovú adresu."];
        }

        if (string.IsNullOrWhiteSpace(CustomerName) || CustomerName.Trim().Length is < 2 or > 128)
        {
            errors["customerName"] = ["Meno musí mať 2 až 128 znakov."];
        }

        if (string.IsNullOrWhiteSpace(Address?.Street))
        {
            errors["address.street"] = ["Zadajte ulicu a číslo domu."];
        }

        if (string.IsNullOrWhiteSpace(Address?.City))
        {
            errors["address.city"] = ["Zadajte mesto."];
        }

        if (Address?.Zip is null || !ZipPattern().IsMatch(Address.Zip))
        {
            errors["address.zip"] = ["PSČ musí mať tvar 010 01."];
        }

        ValidateLines(errors);
        return errors;
    }

    private void ValidateLines(Dictionary<string, string[]> errors)
    {
        if (Lines is not { Count: > 0 })
        {
            errors["lines"] = ["Košík je prázdny."];
            return;
        }

        if (Lines.Count > MaxLines)
        {
            errors["lines"] = [$"Objednávka môže mať najviac {MaxLines} položiek."];
        }

        if (Lines.Select(line => line.ProductId).Distinct().Count() != Lines.Count)
        {
            errors["lines"] = ["Každý produkt môže byť v objednávke len raz."];
        }

        for (var i = 0; i < Lines.Count; i++)
        {
            if (Lines[i].Quantity is < 1 or > MaxQuantity)
            {
                errors[$"lines[{i}].quantity"] = [$"Množstvo musí byť medzi 1 a {MaxQuantity}."];
            }
        }
    }

    private static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email)
        && email.Length <= 256
        && MailAddress.TryCreate(email, out var address)
        && address.Address == email.Trim()
        && address.Host.Contains('.', StringComparison.Ordinal);

    [GeneratedRegex(@"^\d{3} ?\d{2}$")]
    private static partial Regex ZipPattern();
}
