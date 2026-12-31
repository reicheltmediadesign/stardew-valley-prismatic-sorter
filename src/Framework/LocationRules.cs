using StardewValley;
using StardewValley.Locations;

namespace PrismaticSorter.Framework;

/// <summary>Decides where a sorting chest may be placed.</summary>
internal static class LocationRules
{
    public static bool IsAllowedLocation(GameLocation? location, ModConfig config)
    {
        if (location is null)
            return false;

        // outdoors the chest is tied to farmland, otherwise it would end up sorting the whole valley
        if (location.IsOutdoors)
            return config.AllowOnFarm && IsFarmGround(location);

        if (config.AllowInAnyIndoorLocation)
            return true;

        // farmhouse and cellar are not building interiors, so they need naming
        if (location is FarmHouse or Cellar)
            return true;

        if (location.IsGreenhouse)
            return true;

        // covers sheds, barns, coops, cabins and modded farm buildings
        return location.ParentBuilding is not null;
    }

    /// <summary>Whether an outdoor location is farmland the player works on.</summary>
    public static bool IsFarmGround(GameLocation location)
    {
        // IsFarm also covers modded farm maps; IslandWest is the island farm and does not set it
        return location is Farm or IslandWest || location.IsFarm;
    }
}
