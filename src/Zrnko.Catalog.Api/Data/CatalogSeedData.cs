using Zrnko.Contracts;
using static Zrnko.Contracts.SeedProducts;

namespace Zrnko.Catalog.Api.Data;

public static class CatalogSeedData
{
    private static readonly Guid EspressoId = Guid.Parse("e28b4e4e-c17f-4d33-80ff-0cb90f16bab4");
    private static readonly Guid FilterId = Guid.Parse("e90ae67f-b1a9-497e-b27c-ebd560b94b63");
    private static readonly Guid TeaId = Guid.Parse("079e7cfc-7e35-4cbf-a9bc-3cabd97e6b95");
    private static readonly Guid EquipmentId = Guid.Parse("b7897004-fbd9-4cba-963f-1f87b8421600");

    public static IReadOnlyList<Category> Categories =>
    [
        new()
        {
            Id = EspressoId,
            Slug = SeedProducts.Categories.Espresso,
            Name = "Zrnková káva",
            Description = "Kávy pražené na espresso a mliečne nápoje. Telo, sladkosť a čokoládové tóny.",
            SortOrder = 1,
        },
        new()
        {
            Id = FilterId,
            Slug = SeedProducts.Categories.Filter,
            Name = "Filtrovaná káva",
            Description = "Svetlejšie praženie pre V60, Chemex či AeroPress. Ovocie, kvety a čistá chuť.",
            SortOrder = 2,
        },
        new()
        {
            Id = TeaId,
            Slug = SeedProducts.Categories.Tea,
            Name = "Čaj",
            Description = "Sypané čaje od malých pestovateľov a bylinky zo slovenských lúk.",
            SortOrder = 3,
        },
        new()
        {
            Id = EquipmentId,
            Slug = SeedProducts.Categories.Equipment,
            Name = "Pomôcky",
            Description = "Mlynčeky, drippery a kanvice, s ktorými sa doma pripravuje káva ako v kaviarni.",
            SortOrder = 4,
        },
    ];

    public static IReadOnlyList<Product> Products =>
    [
        Coffee(BraziliaCerrado, EspressoId, "Brazília Cerrado", 12.90m, 250,
            "Poctivá klasika na espresso s tónmi mliečnej čokolády a pražených orieškov.",
            "Farma Fazenda Pantano leží v regióne Cerrado Mineiro vo výške 1 150 m n. m. Odrody Yellow Catuaí a Mundo Novo sú spracované prírodnou metódou a sušené na terasách, vďaka čomu je káva sladká, s nízkou kyslosťou a plným telom. V cappuccine pripomína lieskovooriškový krém.",
            "Brazília, Minas Gerais", "Stredné", ["mliečna čokoláda", "lieskový orech", "karamel"]),

        Coffee(KolumbiaHuila, EspressoId, "Kolumbia Huila", 13.90m, 250,
            "Vyvážená káva s jemnou kyslosťou červeného jablka a sladkosťou trstinového cukru.",
            "Káva od družstva Asociación de Productores de Pitalito, ktoré združuje 42 malých farmárov. Mytá metóda a pomalé sušenie na vyvýšených lôžkach dávajú šťavnatú, čistú šálku. Výborná ako espresso aj ako flat white.",
            "Kolumbia, Huila", "Stredné", ["červené jablko", "trstinový cukor", "kakao"]),

        Coffee(GuatemalaAntigua, EspressoId, "Guatemala Antigua", 14.50m, 250,
            "Plné telo, horká čokoláda a korenistý dozvuk z vulkanických pôd.",
            "Farma Finca La Azotea sa nachádza v údolí Antigua obklopenom tromi sopkami. Minerálne bohatá pôda a chladné noci spomaľujú dozrievanie plodov. Výsledkom je hutná, korenistá káva, ktorá vynikne v espresse aj v moka kanvičke.",
            "Guatemala, Antigua", "Stredne tmavé", ["horká čokoláda", "škorica", "sušená slivka"]),

        Coffee(ZmesFatra, EspressoId, "Espresso zmes Fatra", 11.90m, 250,
            "Naša domáca zmes Brazílie a Etiópie, ktorú pijeme každé ráno v pražiarni.",
            "Dve tretiny brazílskeho Cerrada dodávajú telo a sladkosť, tretina etiópskej Guji prináša jemnú ovocnosť. Zmes sme ladili tak, aby odpustila aj domáci kávovar a v mlieku chutila ako čokoládová tyčinka s lesným ovocím.",
            "Brazília a Etiópia", "Stredne tmavé", ["čokoládová tyčinka", "lesné ovocie", "melasa"]),

        Coffee(EtiopiaYirgacheffe, FilterId, "Etiópia Yirgacheffe", 15.90m, 250,
            "Kvetinová, čajová a citrusová. Káva, pre ktorú si ľudia kúpia prvý dripper.",
            "Stanica Konga v zóne Gedeo spracúva čerešne od viac ako 600 drobných pestovateľov. Heirloom odrody rastú vo výške 2 000 m n. m. Mytá metóda zvýrazňuje jazmín, bergamot a citrónovú kôru. Odporúčame pomer 1 : 16 a vodu s teplotou 94 °C.",
            "Etiópia, Yirgacheffe", "Svetlé", ["jazmín", "bergamot", "citrónová kôra"]),

        Coffee(KenaNyeri, FilterId, "Keňa Nyeri AA", 17.50m, 250,
            "Výrazná kyslosť čiernych ríbezlí a sladkosť paradajkového džemu.",
            "Fabrika Gatomboya v okrese Nyeri patrí k legendám kenskej kávy. Odrody SL28 a SL34 a dvojitá fermentácia dávajú šťavnatú šálku s jasnou kyslosťou. Najviac vynikne vo V60 alebo v Kalita Wave.",
            "Keňa, Nyeri", "Svetlé", ["čierne ríbezle", "grapefruit", "paradajkový džem"]),

        Coffee(RwandaNyamasheke, FilterId, "Rwanda Nyamasheke", 16.20m, 250,
            "Jemná a sladká ako čerešňový koláč, s tónom čierneho čaju.",
            "Stanica Kanzu na brehu jazera Kivu spracúva kávu od žien z družstva Abakundakawa. Odroda Red Bourbon, mytá metóda a sušenie v tieni dávajú elegantnú šálku s dlhým sladkým dozvukom.",
            "Rwanda, Nyamasheke", "Svetlé", ["čerešňa", "čierny čaj", "trstinový cukor"]),

        Coffee(PanamaGeisha, FilterId, "Panama Geisha", 29.90m, 100,
            "Limitovaná edícia z Boquete. Broskyňa, jazmín a med v každom dúšku.",
            "Odroda Geisha z farmy Hacienda La Esmeralda patrí medzi najoceňovanejšie kávy sveta. Pražíme ju veľmi jemne, aby vynikla jej kvetinová vôňa a sladkosť bielych broskýň. Každú sezónu máme len niekoľko kilogramov.",
            "Panama, Boquete", "Svetlé", ["biela broskyňa", "jazmín", "agátový med"]),

        Tea(SenchaKagoshima, "Sencha Kagoshima", 9.90m, 80,
            "Japonský zelený čaj s vôňou čerstvo pokosenej trávy a jemnou umami sladkosťou.",
            "Pochádza z prvého jarného zberu na plantáži v prefektúre Kagošima. Lístky sú krátko naparené, takže si zachovávajú sviežu zelenú farbu. Lúhujte 1 minútu vo vode s teplotou 70 °C, lístky vydržia tri nálevy.",
            "Japonsko, Kagošima", ["čerstvá tráva", "morská riasa", "edamame"]),

        Tea(EarlGrey, "Earl Grey s bergamotom", 7.90m, 100,
            "Čierny čaj z Assamu s pravým olejom z kalábrijského bergamotu.",
            "Žiadne umelé arómy. Základom je celolistový čierny čaj z Assamu, ktorý ochucujeme olejom z bergamotov z Kalábrie a dopĺňame lupeňmi nevädze. Skvelý s kvapkou mlieka aj samotný.",
            "India, Assam", ["bergamot", "slad", "citrusová kôra"]),

        Tea(Darjeeling, "Darjeeling First Flush", 12.50m, 50,
            "Prvý jarný zber z úpätia Himalájí. Muškátové hrozno a jemná kvetinovosť.",
            "Čaj zo záhrady Castleton, zbieraný v marci. Ľahko oxidované lístky dávajú svetlý, jantárový nálev s charakteristickým muškátovým tónom. Lúhujte 3 minúty vo vode s teplotou 85 °C.",
            "India, Darjeeling", ["muškátové hrozno", "kvety", "mandle"]),

        Tea(TatranskaZmes, "Tatranská bylinková zmes", 6.90m, 60,
            "Mäta, materina dúška a lipový kvet zo slovenských lúk. Bez kofeínu.",
            "Bylinky pre nás zbiera rodina z Liptova na lúkach pod Tatrami. Sušia sa pomaly v tieni, aby si zachovali silice. Zmes upokojí po dlhom dni a skvele chutí aj vychladená s plátkom citróna.",
            "Slovensko, Liptov", ["mäta", "lipový kvet", "materina dúška"]),

        Equipment(MlynchekKonus, "Ručný mlynček Kónus", 89.00m,
            "Kužeľové oceľové žarnovy a 40 nastavení hrubosti od espressa po French press.",
            "Telo z eloxovaného hliníka, kužeľové žarnovy z nerezovej ocele a dvojité ložisko zaručujú rovnomerné mletie. Do zásobníka sa zmestí 25 g kávy, takže pripravíte až dve šálky naraz. Mlynček sa rozoberá bez náradia."),

        Equipment(DripperV60, "Keramický dripper", 29.90m,
            "Kónický dripper so špirálovým rebrovaním pre čistú a sladkú filtrovanú kávu.",
            "Ručne glazovaná keramika z dielne v Modre drží teplotu počas celej prípravy. Veľkosť 02 je ideálna na 1 až 3 šálky a pasuje na väčšinu hrnčekov aj karáf. Kompatibilný s papierovými filtrami typu V60."),

        Equipment(KanvicaHusiKrk, "Kanvica s husím krkom", 64.90m,
            "Elektrická kanvica s presnou reguláciou teploty a tenkou výlevkou.",
            "Teplotu nastavíte po jednom stupni od 40 do 100 °C a kanvica ju udrží až 60 minút. Tenká zahnutá výlevka umožní rovnomerne zaliať kávu v drippri. Objem 0,9 l, matná čierna povrchová úprava."),

        Equipment(VahaCasovac, "Váha s časovačom", 44.90m,
            "Presnosť na 0,1 g a vstavaný časovač pre opakovateľné recepty.",
            "Silikónová podložka chráni displej pred horúcou vodou, automatické spustenie časovača odštartuje meranie s prvou kvapkou. Nabíja sa cez USB-C a vydrží viac ako mesiac denného používania."),
    ];

    private static Product Coffee(
        SeedProduct seed, Guid categoryId, string name, decimal price, int weightGrams,
        string shortDescription, string description, string origin, string roastLevel, List<string> tastingNotes) =>
        new()
        {
            Id = seed.Id,
            Sku = seed.Sku,
            Slug = seed.Slug,
            CategoryId = categoryId,
            Name = name,
            Price = price,
            WeightGrams = weightGrams,
            ShortDescription = shortDescription,
            Description = description,
            Origin = origin,
            RoastLevel = roastLevel,
            TastingNotes = tastingNotes,
            ImageFileName = $"{seed.Slug}.svg",
        };

    private static Product Tea(
        SeedProduct seed, string name, decimal price, int weightGrams,
        string shortDescription, string description, string origin, List<string> tastingNotes) =>
        new()
        {
            Id = seed.Id,
            Sku = seed.Sku,
            Slug = seed.Slug,
            CategoryId = TeaId,
            Name = name,
            Price = price,
            WeightGrams = weightGrams,
            ShortDescription = shortDescription,
            Description = description,
            Origin = origin,
            TastingNotes = tastingNotes,
            ImageFileName = $"{seed.Slug}.svg",
        };

    private static Product Equipment(SeedProduct seed, string name, decimal price, string shortDescription, string description) =>
        new()
        {
            Id = seed.Id,
            Sku = seed.Sku,
            Slug = seed.Slug,
            CategoryId = EquipmentId,
            Name = name,
            Price = price,
            ShortDescription = shortDescription,
            Description = description,
            ImageFileName = $"{seed.Slug}.svg",
        };
}
