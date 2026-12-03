namespace Zrnko.Loyalty.Api.Domain;

public static class LoyaltyRules
{
    public const int SilverThreshold = 100;
    public const int GoldThreshold = 500;

    public const string Bean = "Zrnko";
    public const string SilverBean = "Strieborné zrnko";
    public const string GoldBean = "Zlaté zrnko";

    public static int PointsFor(decimal orderTotal) => orderTotal <= 0 ? 0 : (int)decimal.Floor(orderTotal);

    public static string TierFor(int points) => points switch
    {
        < SilverThreshold => Bean,
        < GoldThreshold => SilverBean,
        _ => GoldBean,
    };
}
