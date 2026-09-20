using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using PrismaticSorter.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace PrismaticSorter.Patches;

/// <summary>Turns the placed big craftable into a real chest and keeps it out of the wrong rooms.</summary>
internal static class PlacementPatches
{
    public static void Apply(Harmony harmony, IMonitor monitor)
    {
        harmony.Patch(
            original: AccessTools.DeclaredMethod(typeof(SObject), nameof(SObject.canBePlacedHere)),
            postfix: new HarmonyMethod(typeof(PlacementPatches), nameof(After_CanBePlacedHere))
        );
        harmony.Patch(
            original: AccessTools.DeclaredMethod(typeof(SObject), nameof(SObject.placementAction)),
            postfix: new HarmonyMethod(typeof(PlacementPatches), nameof(After_PlacementAction))
        );
        monitor.Log("Placement patches applied.", LogLevel.Trace);
    }

    private static void After_CanBePlacedHere(SObject __instance, GameLocation l, ref bool __result)
    {
        try
        {
            if (!__result || __instance.QualifiedItemId != ModIds.QualifiedItemId)
                return;

            if (!LocationRules.IsAllowedLocation(l, ModEntry.Config))
                __result = false;
        }
        catch (Exception ex)
        {
            ModEntry.Mon.LogOnce($"Failed checking placement: {ex}", LogLevel.Error);
        }
    }

    private static void After_PlacementAction(SObject __instance, GameLocation location, int x, int y, ref bool __result)
    {
        try
        {
            if (!__result || __instance.QualifiedItemId != ModIds.QualifiedItemId)
                return;

            Vector2 tile = new(x / 64, y / 64);
            if (!location.Objects.TryGetValue(tile, out SObject? placed))
                return;

            // another mod may have put something else on this tile
            if (placed is Chest || placed.QualifiedItemId != ModIds.QualifiedItemId)
                return;

            Chest chest = new(playerChest: true, tile, __instance.ItemId)
            {
                shakeTimer = 50
            };
            chest.modData[ModIds.SorterFlag] = "1";
            chest.modData[ModIds.ModeKey] = ModEntry.Config.GetDefaultMode().ToKey();
            chest.modData.Remove(ModIds.WorkingFlag);
            chest.resetLidFrame();

            location.Objects[tile] = chest;
            ModEntry.Registry?.Register(location, chest, tile);
        }
        catch (Exception ex)
        {
            ModEntry.Mon.LogOnce($"Failed placing the sorting chest: {ex}", LogLevel.Error);
        }
    }
}
