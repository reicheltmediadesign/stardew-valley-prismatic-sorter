using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Moves one item per chest per tick into its target chest. Host only.</summary>
internal class SortingEngine
{
    /// <summary>How many items to test per tick before giving the chest a rest.</summary>
    private const int MaxChecksPerTick = 8;

    /// <summary>Extra idle ticks before a sorting run counts as finished, to avoid flicker between moves.</summary>
    private const int IdleGraceTicks = 30;

    private readonly ModConfig Config;
    private readonly SorterRegistry Registry;
    private readonly Effects Effects;
    private readonly IMonitor Monitor;

    public SortingEngine(ModConfig config, SorterRegistry registry, Effects effects, IMonitor monitor)
    {
        this.Config = config;
        this.Registry = registry;
        this.Effects = effects;
        this.Monitor = monitor;
    }

    public void Tick(uint tick)
    {
        foreach (SorterState state in this.Registry.Snapshot())
        {
            if (state.Dead)
                continue;
            this.TickOne(state, tick);
        }

        this.Registry.PruneDead();
    }

    /// <summary>Run a single sorting step regardless of the cooldown, for the debug command.</summary>
    public bool Step(SorterState state, uint tick)
    {
        state.CooldownTicks = 0;
        state.Rejected.Clear();
        return this.TrySortOne(state, tick);
    }

    /// <summary>End all sorting runs, so no transient state reaches the save file.</summary>
    public void StopAll()
    {
        foreach (SorterState state in this.Registry.Snapshot())
            this.SetWorking(state, false);
    }

    private void TickOne(SorterState state, uint tick)
    {
        // the chest may have been picked up, replaced or its building torn down
        if (!state.Location.Objects.TryGetValue(state.Tile, out StardewValley.Object? placed) || !ReferenceEquals(placed, state.Chest))
        {
            state.Dead = true;
            this.SetWorking(state, false);
            return;
        }

        if (state.Chest.shakeTimer > 0)
            state.Chest.shakeTimer--;

        // somebody has the sorter open: do not move items out from under their cursor
        if (state.Chest.GetMutex().IsLocked())
        {
            this.SetWorking(state, false);
            return;
        }

        this.RefreshRejections(state, tick);

        if (state.CooldownTicks > 0)
        {
            state.CooldownTicks--;
            this.TickIdle(state);
            return;
        }

        if (!this.TrySortOne(state, tick))
            this.TickIdle(state);
    }

    private bool TrySortOne(SorterState state, uint tick)
    {
        if (state.Index is null || tick - state.IndexTick > (uint)(this.Config.TargetRefreshSeconds * 60))
        {
            state.Index = TargetIndex.Build(state.Location, this.Config, state.Tile);
            state.IndexTick = tick;
        }

        IInventory items = state.Chest.GetItemsForPlayer();
        SortMode mode = state.Mode;
        int checks = 0;

        for (int i = 0; i < items.Count && checks < MaxChecksPerTick; i++)
        {
            Item? item = items[i];
            if (item is null)
                continue;

            string key = $"{item.QualifiedItemId}|{item.Quality}";
            if (state.Rejected.Contains(key))
                continue;
            checks++;

            TargetEntry? target = FindEntry(state, item, mode);
            if (target is null)
            {
                state.Rejected.Add(key);
                continue;
            }

            int before = item.Stack;
            Item? leftover = target.Chest.addItem(item);
            int moved = before - (leftover?.Stack ?? 0);
            if (moved <= 0)
            {
                state.Rejected.Add(key);
                continue;
            }

            if (leftover is null)
                items[i] = null;
            state.Chest.clearNulls();

            if (this.Config.DebugLogging)
                this.Monitor.Log($"Moved {moved}x {item.QualifiedItemId} from {state.Location.NameOrUniqueName} {state.Tile} to {target.Tile}.", LogLevel.Debug);

            this.SetWorking(state, true);
            this.Effects.OnItemSorted(state, target.Chest, target.Tile, item);
            state.CooldownTicks = this.Config.GetTicksPerItem();
            state.LastSignature = GetContentSignature(state.Chest.GetItemsForPlayer());
            state.Index = null;
            return true;
        }

        return false;
    }

    private static TargetEntry? FindEntry(SorterState state, Item item, SortMode mode)
    {
        Chest? chest = ChestMatcher.TryFindTarget(item, state.Index!, mode, state.Tile);
        if (chest is null)
            return null;

        foreach (TargetEntry entry in state.Index!.Entries)
        {
            if (ReferenceEquals(entry.Chest, chest))
                return entry;
        }

        return null;
    }

    /// <summary>Let rejected items be retried once the chest contents change or enough time passed.</summary>
    private void RefreshRejections(SorterState state, uint tick)
    {
        int signature = GetContentSignature(state.Chest.GetItemsForPlayer());
        if (signature != state.LastSignature)
        {
            state.Rejected.Clear();
            state.LastSignature = signature;
            state.LastRetryTick = tick;
            return;
        }

        if (state.Rejected.Count > 0 && tick - state.LastRetryTick > (uint)(this.Config.RetrySeconds * 60))
        {
            state.Rejected.Clear();
            state.Index = null;
            state.LastRetryTick = tick;
        }
    }

    private void TickIdle(SorterState state)
    {
        if (!state.Working)
            return;

        if (++state.IdleTicks > this.Config.GetTicksPerItem() + IdleGraceTicks)
            this.SetWorking(state, false);
    }

    private void SetWorking(SorterState state, bool working)
    {
        if (working)
            state.IdleTicks = 0;
        if (state.Working == working)
            return;

        state.Working = working;
        if (working)
            state.Chest.modData[ModIds.WorkingFlag] = "1";
        else
            state.Chest.modData.Remove(ModIds.WorkingFlag);

        this.Effects.OnWorkingChanged(state, working);
    }

    private static int GetContentSignature(IInventory items)
    {
        int hash = 17;
        foreach (Item? item in items)
        {
            hash = item is null
                ? hash * 31
                : (hash * 31) + item.QualifiedItemId.GetHashCode() + (item.Stack * 397) + (item.Quality << 24);
        }

        return hash;
    }
}
