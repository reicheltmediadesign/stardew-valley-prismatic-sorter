using System;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Picks the chest an item belongs in. Side-effect free so it can be tested from the console.</summary>
internal static class ChestMatcher
{
    private const int ScoreStackMerge = 1000;
    private const int ScoreSameItem = 800;
    private const int ScoreSameCategory = 400;

    /// <summary>Find the best chest for an item, or null if none fits.</summary>
    /// <param name="item">The item to place.</param>
    /// <param name="index">The candidate chests in the room.</param>
    /// <param name="mode">How eagerly to match.</param>
    /// <param name="sorterTile">The tile of the sorting chest, used to prefer nearby chests.</param>
    public static Chest? TryFindTarget(Item item, TargetIndex index, SortMode mode, Vector2 sorterTile)
    {
        Chest? best = null;
        Candidate bestScore = default;

        foreach (TargetEntry entry in index.Entries)
        {
            if (entry.Chest.GetMutex().IsLocked())
                continue;

            Candidate candidate = Score(item, entry, mode, sorterTile);
            if (candidate.Score <= 0)
                continue;

            if (best is null || candidate.BeatsCurrent(bestScore))
            {
                best = entry.Chest;
                bestScore = candidate;
            }
        }

        return best;
    }

    private static Candidate Score(Item item, TargetEntry entry, SortMode mode, Vector2 sorterTile)
    {
        Candidate candidate = new()
        {
            Distance = (int)(Math.Abs(entry.Tile.X - sorterTile.X) + Math.Abs(entry.Tile.Y - sorterTile.Y)),
            TileOrder = (int)((entry.Tile.Y * 1000) + entry.Tile.X),
            FreeSlots = entry.FreeSlots
        };

        bool hasSameItem = entry.ItemCounts.TryGetValue(item.ItemId, out int sameItemStacks);

        // the item can join an existing stack: no extra slot needed, and exactly what a player expects
        if (hasSameItem)
        {
            int room = GetRoomInExistingStacks(entry.Chest, item);
            if (room > 0)
            {
                candidate.Score = ScoreStackMerge + Math.Min(99, room);
                candidate.Matches = sameItemStacks;
                return candidate;
            }
        }

        if (entry.FreeSlots <= 0)
            return candidate;

        // same item, but every stack is full: it still belongs here
        if (hasSameItem)
        {
            candidate.Score = ScoreSameItem + sameItemStacks;
            candidate.Matches = sameItemStacks;
            return candidate;
        }

        if (mode == SortMode.Category && item.Category != 0 && entry.CategoryCounts.TryGetValue(item.Category, out int categoryStacks))
        {
            candidate.Score = ScoreSameCategory + Math.Min(50, categoryStacks);
            candidate.Matches = categoryStacks;
        }

        return candidate;
    }

    private static int GetRoomInExistingStacks(Chest chest, Item item)
    {
        int room = 0;
        IInventory items = chest.GetItemsForPlayer();
        foreach (Item? slot in items)
        {
            if (slot is null || !slot.canStackWith(item))
                continue;
            room += Math.Max(0, slot.maximumStackSize() - slot.Stack);
        }

        return room;
    }

    /// <summary>A scored chest. Ties are broken deterministically so host and clients never disagree.</summary>
    private struct Candidate
    {
        public int Score;
        public int Matches;
        public int FreeSlots;
        public int Distance;
        public int TileOrder;

        public bool BeatsCurrent(Candidate current)
        {
            if (this.Score != current.Score)
                return this.Score > current.Score;
            if (this.Matches != current.Matches)
                return this.Matches > current.Matches;

            // prefer consolidating into a fuller chest over scattering items around
            if (this.FreeSlots != current.FreeSlots)
                return this.FreeSlots < current.FreeSlots;
            if (this.Distance != current.Distance)
                return this.Distance < current.Distance;
            return this.TileOrder < current.TileOrder;
        }
    }
}
