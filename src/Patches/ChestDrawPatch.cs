using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PrismaticSorter.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;

namespace PrismaticSorter.Patches;

/// <summary>Draws the sorting chest with the prismatic star and the machine pulse.</summary>
/// <remarks>
/// Chest.draw overrides Object.draw completely and never calls getScale(), so the pulse has to be
/// reproduced here. We always take over drawing rather than only while working: it keeps one code path,
/// lets the star glow all the time, and sidesteps the vanilla branch for coloured chests, which expects
/// a different spritesheet layout than ours.
/// </remarks>
internal static class ChestDrawPatch
{
    public static void Apply(Harmony harmony, IMonitor monitor)
    {
        harmony.Patch(
            original: AccessTools.DeclaredMethod(typeof(Chest), nameof(Chest.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
            prefix: new HarmonyMethod(typeof(ChestDrawPatch), nameof(Before_Draw))
        );
        monitor.Log("Chest draw patch applied.", LogLevel.Trace);
    }

    private static bool Before_Draw(Chest __instance, SpriteBatch spriteBatch, int x, int y, float alpha)
    {
        try
        {
            if (__instance.QualifiedItemId != ModIds.QualifiedItemId)
                return true;

            ParsedItemData data = ItemRegistry.GetDataOrErrorItem(__instance.QualifiedItemId);
            Texture2D texture = data.GetTexture();

            Vector2 scaleFactor = GetPulse(__instance);
            int shake = __instance.shakeTimer > 0 ? Game1.random.Next(-1, 2) : 0;

            Vector2 position = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, (y * 64) - 64));
            Rectangle destination = new(
                (int)(position.X - (scaleFactor.X / 2f)) + shake,
                (int)(position.Y - (scaleFactor.Y / 2f)) + shake,
                (int)(64f + scaleFactor.X),
                (int)(128f + (scaleFactor.Y / 2f))
            );

            float layer = Math.Max(0f, (((y + 1) * 64) - 24) / 10000f) + (x * 1E-05f);
            Color tint = Color.White * alpha;

            spriteBatch.Draw(texture, destination, data.GetSourceRect(), tint, 0f, Vector2.Zero, SpriteEffects.None, layer);
            spriteBatch.Draw(texture, destination, data.GetSourceRect(0, ChestLid.Get(__instance)), tint, 0f, Vector2.Zero, SpriteEffects.None, layer + 1E-05f);
            spriteBatch.Draw(texture, destination, data.GetSourceRect(0, ModIds.StarOverlayFrame), Utility.GetPrismaticColor() * alpha, 0f, Vector2.Zero, SpriteEffects.None, layer + 2E-05f);

            return false;
        }
        catch (Exception ex)
        {
            // a throwing draw prefix would crash every frame, so fall back to vanilla
            ModEntry.Mon.LogOnce($"Failed drawing the sorting chest, falling back to the vanilla look: {ex}", LogLevel.Error);
            return true;
        }
    }

    /// <summary>The squash and stretch of a working machine, copied from Object.getScale.</summary>
    private static Vector2 GetPulse(Chest chest)
    {
        if (!ModEntry.Config.PulseWhileWorking || !chest.modData.ContainsKey(ModIds.WorkingFlag))
            return Vector2.Zero;

        chest.scale.X -= 0.1f;
        chest.scale.Y += 0.1f;
        if (chest.scale.X <= 0f)
            chest.scale.X = 10f;
        if (chest.scale.Y >= 10f)
            chest.scale.Y = 0f;

        return new Vector2(Math.Abs(chest.scale.X - 5f), Math.Abs(chest.scale.Y - 5f)) * 4f;
    }
}
