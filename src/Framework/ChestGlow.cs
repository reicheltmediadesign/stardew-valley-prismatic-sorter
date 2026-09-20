using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Gives every placed sorting chest a faint light of its own.</summary>
/// <remarks>
/// Light sources are local to each player and the game drops them when the location changes, so this
/// runs on every client and simply re-adds whatever is missing. It keys the lights by tile, which stays
/// stable across a rebuild and lets a chest that was picked up lose its light on the next pass.
/// </remarks>
internal class ChestGlow
{
    /// <summary>How often to check the room, in update ticks.</summary>
    private const int RefreshTicks = 30;

    private readonly ModConfig Config;
    private readonly HashSet<string> Active = new();
    private GameLocation? Location;

    public ChestGlow(ModConfig config)
    {
        this.Config = config;
    }

    public void Tick(uint tick)
    {
        if (tick % RefreshTicks != 0)
            return;

        GameLocation? location = Game1.currentLocation;
        if (!ReferenceEquals(location, this.Location))
        {
            this.Clear();
            this.Location = location;
        }

        if (location is null || !this.Config.ChestGlow)
        {
            this.Clear();
            return;
        }

        this.Refresh(location);
    }

    public void Clear()
    {
        foreach (string id in this.Active)
            Utility.removeLightSource(id);
        this.Active.Clear();
    }

    private void Refresh(GameLocation location)
    {
        HashSet<string> wanted = new();

        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
        {
            if (pair.Value is not Chest chest || !SorterRegistry.IsSorter(chest))
                continue;

            string id = GetId(pair.Key);
            wanted.Add(id);
            this.Active.Add(id);

            // the game clears its light sources on every location change, so put ours back
            if (!Game1.currentLightSources.ContainsKey(id))
            {
                Vector2 position = (pair.Key * 64f) + new Vector2(32f, 32f);
                Game1.currentLightSources[id] = new LightSource(id, LightSource.cauldronLight, position, this.Config.ChestGlowRadius, Color.White);
            }
        }

        this.Active.RemoveWhere(id =>
        {
            if (wanted.Contains(id))
                return false;
            Utility.removeLightSource(id);
            return true;
        });
    }

    private static string GetId(Vector2 tile)
    {
        return $"{ModIds.UniqueId}/chest/{(int)tile.X}_{(int)tile.Y}";
    }
}
