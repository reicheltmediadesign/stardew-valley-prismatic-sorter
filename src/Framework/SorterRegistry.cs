using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Tracks every placed sorting chest. Host only.</summary>
internal class SorterRegistry
{
    private readonly Dictionary<GameLocation, List<SorterState>> ByLocation = new();
    private readonly ModConfig Config;

    public SorterRegistry(ModConfig config)
    {
        this.Config = config;
    }

    public int Count
    {
        get
        {
            int count = 0;
            foreach (List<SorterState> states in this.ByLocation.Values)
                count += states.Count;
            return count;
        }
    }

    /// <summary>Scan every location. Cheap enough to run once per day and after loading a save.</summary>
    public void RebuildAll()
    {
        this.ByLocation.Clear();
        Utility.ForEachLocation(location =>
        {
            this.RescanLocation(location);
            return true;
        });
    }

    public void RescanLocation(GameLocation? location)
    {
        if (location is null)
            return;

        List<SorterState> states = new();
        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
        {
            if (pair.Value is not Chest chest || !IsSorter(chest))
                continue;

            this.Heal(chest);
            states.Add(new SorterState(location, chest, pair.Key, this.Config));
        }

        if (states.Count > 0)
            this.ByLocation[location] = states;
        else
            this.ByLocation.Remove(location);
    }

    public SorterState Register(GameLocation location, Chest chest, Vector2 tile)
    {
        if (!this.ByLocation.TryGetValue(location, out List<SorterState>? states))
            this.ByLocation[location] = states = new List<SorterState>();

        foreach (SorterState existing in states)
        {
            if (existing.Tile == tile)
            {
                existing.Dead = true;
                break;
            }
        }

        this.Heal(chest);
        SorterState state = new(location, chest, tile, this.Config);
        states.Add(state);
        return state;
    }

    /// <summary>A snapshot of all tracked chests, safe to iterate while states are marked dead.</summary>
    public List<SorterState> Snapshot()
    {
        List<SorterState> all = new();
        foreach (List<SorterState> states in this.ByLocation.Values)
            all.AddRange(states);
        return all;
    }

    public void PruneDead()
    {
        List<GameLocation>? empty = null;
        foreach (KeyValuePair<GameLocation, List<SorterState>> pair in this.ByLocation)
        {
            pair.Value.RemoveAll(state => state.Dead);
            if (pair.Value.Count == 0)
                (empty ??= new List<GameLocation>()).Add(pair.Key);
        }

        if (empty is null)
            return;

        foreach (GameLocation location in empty)
            this.ByLocation.Remove(location);
    }

    /// <summary>Force the target chest list to be rebuilt, either everywhere or in one location.</summary>
    public void InvalidateIndexes(GameLocation? location = null)
    {
        foreach (KeyValuePair<GameLocation, List<SorterState>> pair in this.ByLocation)
        {
            if (location is not null && pair.Key != location)
                continue;
            foreach (SorterState state in pair.Value)
                state.Index = null;
        }
    }

    public void Clear()
    {
        this.ByLocation.Clear();
    }

    /// <summary>Restore the markers a chest needs, so it keeps working after an update or a stray edit.</summary>
    private void Heal(Chest chest)
    {
        chest.modData[ModIds.SorterFlag] = "1";
        if (!chest.modData.ContainsKey(ModIds.ModeKey))
            chest.modData[ModIds.ModeKey] = this.Config.GetDefaultMode().ToKey();
    }

    public static bool IsSorter(Chest chest)
    {
        return chest.modData.ContainsKey(ModIds.SorterFlag) || chest.QualifiedItemId == ModIds.QualifiedItemId;
    }
}
