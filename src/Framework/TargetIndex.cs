using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Locations;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>One candidate chest, with its contents summarised so matching does not rescan every slot.</summary>
internal class TargetEntry
{
    public TargetEntry(Chest chest, Vector2 tile)
    {
        this.Chest = chest;
        this.Tile = tile;
    }

    public Chest Chest { get; }
    public Vector2 Tile { get; }

    /// <summary>Unqualified item IDs present in the chest, mapped to how many stacks hold them.</summary>
    public Dictionary<string, int> ItemCounts { get; } = new();

    /// <summary>Item categories present in the chest, mapped to how many stacks hold them.</summary>
    public Dictionary<int, int> CategoryCounts { get; } = new();

    public int FreeSlots { get; set; }
}

/// <summary>The chests one sorter may move items into: everything in the same room, or on the same farm. Rebuilt every few seconds.</summary>
internal class TargetIndex
{
    public List<TargetEntry> Entries { get; } = new();

    /// <summary>Collect the chests a sorter can reach.</summary>
    /// <param name="location">The room or outdoor area the sorter stands in.</param>
    /// <param name="config">The mod settings.</param>
    /// <param name="sorterTile">The tile of the sorting chest, for the range limit.</param>
    public static TargetIndex Build(GameLocation location, ModConfig config, Vector2 sorterTile)
    {
        TargetIndex index = new();
        int range = config.MaxTargetDistance;

        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
        {
            if (pair.Value is not Chest chest || !IsUsableTarget(chest, config) || !IsInRange(pair.Key, sorterTile, range))
                continue;
            index.Entries.Add(Describe(chest, pair.Key));
        }

        if (config.IncludeFridge && location is FarmHouse house && house.upgradeLevel > 0 && house.fridge.Value is Chest fridge && !ChestExclusions.IsExcluded(fridge, config))
        {
            Vector2 fridgeTile = Utility.PointToVector2(house.fridgePosition);
            if (IsInRange(fridgeTile, sorterTile, range))
                index.Entries.Add(Describe(fridge, fridgeTile));
        }

        return index;
    }

    /// <summary>Whether a chest is close enough to the sorter. A range of zero means the whole location.</summary>
    private static bool IsInRange(Vector2 tile, Vector2 sorterTile, int range)
    {
        return range <= 0 || Vector2.DistanceSquared(tile, sorterTile) <= (float)range * range;
    }

    private static bool IsUsableTarget(Chest chest, ModConfig config)
    {
        if (!chest.playerChest.Value)
            return false;

        // never feed another sorter, or two of them would pass items back and forth forever
        if (chest.modData.ContainsKey(ModIds.SorterFlag) || chest.QualifiedItemId == ModIds.QualifiedItemId)
            return false;

        if (ChestExclusions.IsExcluded(chest, config))
            return false;

        switch (chest.SpecialChestType)
        {
            case Chest.SpecialChestTypes.Enricher:
            case Chest.SpecialChestTypes.AutoLoader:
                return false;

            case Chest.SpecialChestTypes.JunimoChest:
                return config.IncludeJunimoChests;

            case Chest.SpecialChestTypes.MiniShippingBin:
                return config.IncludeMiniShippingBins;

            default:
                return true;
        }
    }

    private static TargetEntry Describe(Chest chest, Vector2 tile)
    {
        TargetEntry entry = new(chest, tile);
        IInventory items = chest.GetItemsForPlayer();

        int used = 0;
        foreach (Item? item in items)
        {
            if (item is null)
                continue;

            used++;
            entry.ItemCounts.TryGetValue(item.ItemId, out int itemCount);
            entry.ItemCounts[item.ItemId] = itemCount + 1;

            if (item.Category != 0)
            {
                entry.CategoryCounts.TryGetValue(item.Category, out int categoryCount);
                entry.CategoryCounts[item.Category] = categoryCount + 1;
            }
        }

        entry.FreeSlots = chest.GetActualCapacity() - used;
        return entry;
    }
}
