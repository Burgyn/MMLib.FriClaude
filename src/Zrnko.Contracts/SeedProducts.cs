namespace Zrnko.Contracts;

public sealed record SeedProduct(Guid Id, string Sku, string Slug, string CategorySlug);

public static class SeedProducts
{
    public static readonly SeedProduct BraziliaCerrado = new(Guid.Parse("31abef73-1085-44b6-8ff3-4d70f9c1d7e4"), "ZR-ESP-001", "brazilia-cerrado", Categories.Espresso);
    public static readonly SeedProduct KolumbiaHuila = new(Guid.Parse("6290b80b-59dc-4a74-b9db-4cdcb09e83f9"), "ZR-ESP-002", "kolumbia-huila", Categories.Espresso);
    public static readonly SeedProduct GuatemalaAntigua = new(Guid.Parse("bdc03008-f20e-450c-a579-a2f90c3fd8cd"), "ZR-ESP-003", "guatemala-antigua", Categories.Espresso);
    public static readonly SeedProduct ZmesFatra = new(Guid.Parse("44041412-62ce-4c8c-a594-98d337a26df8"), "ZR-ESP-004", "espresso-zmes-fatra", Categories.Espresso);

    public static readonly SeedProduct EtiopiaYirgacheffe = new(Guid.Parse("4fe360c5-35ec-4b39-a2a5-8f3b18428287"), "ZR-FIL-001", "etiopia-yirgacheffe", Categories.Filter);
    public static readonly SeedProduct KenaNyeri = new(Guid.Parse("28d24f7a-f3bf-4a35-97f2-14dbc2525192"), "ZR-FIL-002", "kena-nyeri-aa", Categories.Filter);
    public static readonly SeedProduct RwandaNyamasheke = new(Guid.Parse("49eb9616-2b75-41ec-a3b5-e69e571e1bea"), "ZR-FIL-003", "rwanda-nyamasheke", Categories.Filter);
    public static readonly SeedProduct PanamaGeisha = new(Guid.Parse("4b58a937-a0ce-437a-b531-0b7ca6981189"), "ZR-FIL-004", "panama-geisha", Categories.Filter);

    public static readonly SeedProduct SenchaKagoshima = new(Guid.Parse("fdec4dc5-c572-4b05-820b-4b03f0220d8d"), "ZR-TEA-001", "sencha-kagoshima", Categories.Tea);
    public static readonly SeedProduct EarlGrey = new(Guid.Parse("6cb4854b-6978-471b-a20f-ca4133678852"), "ZR-TEA-002", "earl-grey-bergamot", Categories.Tea);
    public static readonly SeedProduct Darjeeling = new(Guid.Parse("6808e52b-ebad-4256-bcc8-fddc979cc7af"), "ZR-TEA-003", "darjeeling-first-flush", Categories.Tea);
    public static readonly SeedProduct TatranskaZmes = new(Guid.Parse("d2b807dd-ef2f-4abe-bcb5-672b388432c9"), "ZR-TEA-004", "tatranska-bylinkova-zmes", Categories.Tea);

    public static readonly SeedProduct MlynchekKonus = new(Guid.Parse("493386d2-5985-414c-b899-a13cd32cc613"), "ZR-EQP-001", "rucny-mlynchek-konus", Categories.Equipment);
    public static readonly SeedProduct DripperV60 = new(Guid.Parse("caf25d4e-e915-4a5b-b990-79c6dd5dcaf2"), "ZR-EQP-002", "keramicky-dripper", Categories.Equipment);
    public static readonly SeedProduct KanvicaHusiKrk = new(Guid.Parse("0412fcda-9b06-47eb-bd2d-e525bca8da5c"), "ZR-EQP-003", "kanvica-husi-krk", Categories.Equipment);
    public static readonly SeedProduct VahaCasovac = new(Guid.Parse("8d90bc19-97f1-4f7d-88f0-58b13db4661f"), "ZR-EQP-004", "vaha-s-casovacom", Categories.Equipment);

    public static IReadOnlyList<SeedProduct> All { get; } =
    [
        BraziliaCerrado, KolumbiaHuila, GuatemalaAntigua, ZmesFatra,
        EtiopiaYirgacheffe, KenaNyeri, RwandaNyamasheke, PanamaGeisha,
        SenchaKagoshima, EarlGrey, Darjeeling, TatranskaZmes,
        MlynchekKonus, DripperV60, KanvicaHusiKrk, VahaCasovac,
    ];

    public static class Categories
    {
        public const string Espresso = "zrnkova-kava";
        public const string Filter = "filtrovana";
        public const string Tea = "caj";
        public const string Equipment = "pomocky";
    }
}
