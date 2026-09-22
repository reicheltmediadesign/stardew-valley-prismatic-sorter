using System;
using StardewValley.Menus;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Decides which chests a sorter has to leave alone.</summary>
/// <remarks>
/// Meant for co-op partners without the mod: they need one chest they can drop things into without a
/// sorter carrying them off. The colour works for everyone, because the vanilla colour picker sets it
/// and every player can see it. The name needs a mod such as Chests Anywhere to type one in.
/// </remarks>
internal static class ChestExclusions
{
    /// <summary>Where Chests Anywhere keeps the name a player typed.</summary>
    private const string ChestsAnywhereName = "Pathoschild.ChestsAnywhere/Name";

    /// <summary>How many colours the vanilla picker offers, including the uncoloured slot 0.</summary>
    public const int ColorCount = 21;

    /// <summary>The name a player gave a chest, or its item name if none was set.</summary>
    public static string GetName(Chest chest)
    {
        if (chest.modData.TryGetValue(ChestsAnywhereName, out string? name) && !string.IsNullOrWhiteSpace(name))
            return name;

        return chest.DisplayName ?? string.Empty;
    }

    /// <summary>The slot this chest has in the vanilla colour picker, where zero is an uncoloured chest.</summary>
    public static int GetColorIndex(Chest chest)
    {
        return DiscreteColorPicker.getSelectionFromColor(chest.playerChoiceColor.Value);
    }

    /// <summary>Whether a chest is marked as off-limits, so no sorter ever puts anything in it.</summary>
    public static bool IsExcluded(Chest chest, ModConfig config)
    {
        return HasExcludedColor(chest, config) || HasExcludedName(chest, config);
    }

    private static bool HasExcludedColor(Chest chest, ModConfig config)
    {
        // slot 0 is the plain wooden chest, so it doubles as "this rule is off"
        return config.IgnoreChestsWithColor > 0 && GetColorIndex(chest) == config.IgnoreChestsWithColor;
    }

    private static bool HasExcludedName(Chest chest, ModConfig config)
    {
        string marker = config.IgnoreChestsNamed.Trim();
        return marker.Length > 0 && GetName(chest).Contains(marker, StringComparison.OrdinalIgnoreCase);
    }
}
