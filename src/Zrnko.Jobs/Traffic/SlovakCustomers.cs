using System.Globalization;
using System.Text;
using Zrnko.Jobs.Api;

namespace Zrnko.Jobs.Traffic;

public static class SlovakCustomers
{
    private static readonly (string First, string Last)[] Women =
    [
        ("Jana", "Nováková"), ("Zuzana", "Horváthová"), ("Mária", "Kováčová"), ("Katarína", "Vargová"),
        ("Lucia", "Tóthová"), ("Petra", "Baláková"), ("Veronika", "Molnárová"), ("Simona", "Šimková"),
        ("Andrea", "Krajčírová"), ("Michaela", "Lukáčová"), ("Natália", "Hudecová"), ("Eva", "Poláková"),
    ];

    private static readonly (string First, string Last)[] Men =
    [
        ("Peter", "Novák"), ("Martin", "Horváth"), ("Tomáš", "Kováč"), ("Michal", "Varga"),
        ("Jakub", "Tóth"), ("Lukáš", "Balák"), ("Marek", "Molnár"), ("Juraj", "Šimko"),
        ("Ondrej", "Krajčír"), ("Matej", "Lukáč"), ("Filip", "Hudec"), ("Samuel", "Polák"),
    ];

    private static readonly (string City, string Zip)[] Cities =
    [
        ("Žilina", "010 01"), ("Bratislava", "811 01"), ("Košice", "040 01"), ("Banská Bystrica", "974 01"),
        ("Martin", "036 01"), ("Trenčín", "911 01"), ("Nitra", "949 01"), ("Prešov", "080 01"),
        ("Poprad", "058 01"), ("Liptovský Mikuláš", "031 01"), ("Ružomberok", "034 01"), ("Trnava", "917 01"),
    ];

    private static readonly string[] Streets =
    [
        "Hlavná", "Štúrova", "Hurbanova", "Komenského", "Národná", "Mierová",
        "Kvetná", "Sládkovičova", "Hviezdoslavova", "Vajanského", "Moyzesova", "Jesenského",
    ];

    public static IReadOnlyList<Customer> Pool { get; } = CreatePool();

    public static string ToEmailLocalPart(string first, string last) =>
        $"{RemoveDiacritics(first)}.{RemoveDiacritics(last)}".ToLowerInvariant();

    private static List<Customer> CreatePool()
    {
        var people = Women.Concat(Men).ToArray();

        return people
            .Select((person, index) =>
            {
                var (city, zip) = Cities[index % Cities.Length];
                var street = $"{Streets[(index * 5) % Streets.Length]} {(index * 7 % 48) + 1}";

                return new Customer(
                    $"{person.First} {person.Last}",
                    $"{ToEmailLocalPart(person.First, person.Last)}@example.com",
                    new Address(street, city, zip));
            })
            .ToList();
    }

    private static string RemoveDiacritics(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
