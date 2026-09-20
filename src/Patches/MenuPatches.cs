using System;
using System.Reflection;
using HarmonyLib;
using PrismaticSorter.Framework;
using StardewModdingAPI;
using StardewValley.Menus;
using StardewValley.Objects;

namespace PrismaticSorter.Patches;

/// <summary>Hides the vanilla colour picker for sorting chests.</summary>
/// <remarks>
/// We draw the chest ourselves and ignore playerChoiceColor, so the picker would do nothing visible.
/// Hiding it also frees the spot where the mode button goes.
/// </remarks>
internal static class MenuPatches
{
    public static void Apply(Harmony harmony, IMonitor monitor)
    {
        MethodInfo? target = AccessTools.DeclaredMethod(typeof(ItemGrabMenu), "CanHaveColorPicker")
                             ?? AccessTools.DeclaredPropertyGetter(typeof(ItemGrabMenu), "CanHaveColorPicker");
        if (target is null)
        {
            monitor.Log("Could not find ItemGrabMenu.CanHaveColorPicker; the vanilla colour picker stays visible.", LogLevel.Warn);
            return;
        }

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(MenuPatches), nameof(After_CanHaveColorPicker)));
        monitor.Log("Menu patch applied.", LogLevel.Trace);
    }

    private static void After_CanHaveColorPicker(ItemGrabMenu __instance, ref bool __result)
    {
        try
        {
            if (__result && __instance.context is Chest chest && SorterRegistry.IsSorter(chest))
                __result = false;
        }
        catch (Exception ex)
        {
            ModEntry.Mon.LogOnce($"Failed hiding the colour picker: {ex}", LogLevel.Error);
        }
    }
}
