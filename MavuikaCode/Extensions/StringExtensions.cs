using Godot;

namespace Mavuika.MavuikaCode.Extensions;

// Mostly utilities to get asset paths.
public static class StringExtensions
{
    private static string ResolveOrFallback(string folder, string path, string fallbackFile)
    {
        var normalized = path.Replace('\\', '/');
        var candidate = $"{MainFile.ResPath}/images/{folder}/{normalized}";
        if (ResourceLoader.Exists(candidate))
        {
            return candidate;
        }

        return $"{MainFile.ResPath}/images/{folder}/{fallbackFile}";
    }

    public static string ImagePath(this string path) =>
        $"{MainFile.ResPath}/images/{path.Replace('\\', '/')}";

    public static string CardImagePath(this string path) =>
        ResolveOrFallback("card_portraits", path, "card.png");

    public static string BigCardImagePath(this string path) =>
        ResolveOrFallback("card_portraits/big", path, "card.png");

    public static string PowerImagePath(this string path) =>
        ResolveOrFallback("powers", path, "power.png");

    public static string BigPowerImagePath(this string path) =>
        ResolveOrFallback("powers/big", path, "power.png");

    public static string RelicImagePath(this string path) =>
        ResolveOrFallback("relics", path, "relic.png");

    public static string BigRelicImagePath(this string path) =>
        ResolveOrFallback("relics/big", path, "relic.png");

    public static string PotionImagePath(this string path) =>
        ResolveOrFallback("potions", path, "potion.png");

    public static string PotionOutlineImagePath(this string path) =>
        ResolveOrFallback("potions", path, "outline/potion.png");

    public static string CharacterUiPath(this string path) =>
        $"{MainFile.ResPath}/images/charui/{path.Replace('\\', '/')}";
}
