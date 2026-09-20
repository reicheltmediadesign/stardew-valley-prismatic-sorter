using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>How eagerly a sorting chest picks a target chest.</summary>
internal enum SortMode
{
    /// <summary>Only move an item into a chest that already holds that exact item.</summary>
    Exact,

    /// <summary>As <see cref="Exact"/>, but fall back to a chest holding another item of the same category.</summary>
    Category
}

internal static class SortModeExtensions
{
    public const string ExactKey = "exact";
    public const string CategoryKey = "category";

    public static string ToKey(this SortMode mode)
    {
        return mode == SortMode.Category ? CategoryKey : ExactKey;
    }

    /// <summary>Read the mode of a chest, falling back to the configured default.</summary>
    public static SortMode GetMode(Chest chest, ModConfig config)
    {
        return ParseOrDefault(chest.modData.TryGetValue(ModIds.ModeKey, out string? key) ? key : null, config.GetDefaultMode());
    }

    public static SortMode ParseOrDefault(string? key, SortMode fallback = SortMode.Exact)
    {
        return key switch
        {
            CategoryKey => SortMode.Category,
            ExactKey => SortMode.Exact,
            _ => fallback
        };
    }
}
