using StardewValley;
using StardewValley.Locations;

namespace PrismaticSorter.Framework;

/// <summary>Decides where a sorting chest may be placed.</summary>
internal static class LocationRules
{
    public static bool IsAllowedLocation(GameLocation? location, ModConfig config)
    {
        if (location is null || location.IsOutdoors)
            return false;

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
}
