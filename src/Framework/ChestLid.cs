using HarmonyLib;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>Access to the lid animation frame, which the game keeps private.</summary>
internal static class ChestLid
{
    private static readonly AccessTools.FieldRef<Chest, int> CurrentFrame = AccessTools.FieldRefAccess<Chest, int>("currentLidFrame");

    public static int Get(Chest chest)
    {
        return CurrentFrame(chest);
    }

    public static void Open(Chest chest)
    {
        CurrentFrame(chest) = chest.getLastLidFrame();
    }
}
