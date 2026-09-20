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

/// <summary>The chests in one room a sorter may move items into. Rebuilt every few seconds.</summary>
internal class TargetIndex
{
    public List<TargetEntry> Entries { get; } = new();

    public static TargetIndex Build(GameLocation location, ModConfig config)
    {
        TargetIndex index = new();

        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
        {
            if (pair.Value is not Chest chest || !IsUsableTarget(chest, config))
                continue;
            index.Entries.Add(Describe(chest, pair.Key));
        }

        if (config.IncludeFridge && location is FarmHouse house && house.upgradeLevel > 0 && house.fridge.Value is Chest fridge)
            index.Entries.Add(Describe(fridge, Utility.PointToVector2(house.fridgePosition)));

        return index;
    }

    private static bool IsUsableTarget(Chest chest, ModConfig config)
    {
        if (!chest.playerChest.Value)
            return false;

        // never feed another sorter, or two of them would pass items back and forth forever
        if (chest.modData.ContainsKey(ModIds.SorterFlag) || chest.QualifiedItemId == ModIds.QualifiedItemId)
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
