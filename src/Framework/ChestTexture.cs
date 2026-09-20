using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace PrismaticSorter.Framework;

/// <summary>Builds the sorting chest spritesheet at runtime from the vanilla chest sprite.</summary>
/// <remarks>
/// Deriving the sheet instead of shipping a PNG keeps the chest in sync with whatever texture pack the
/// player uses. It is the vanilla chest with its wood recoloured along the gradient of a prismatic shard:
/// every pixel keeps its original brightness, so the shading and the outlines survive, but its hue comes
/// from the shard palette.
/// </remarks>
internal static class ChestTexture
{
    public const int FrameWidth = 16;
    public const int FrameHeight = 32;

    /// <summary>One body frame plus five lid frames, which is what a player chest expects.</summary>
    public const int FrameCount = 6;

    public const int SheetWidth = FrameWidth * FrameCount;

    /// <summary>The vanilla chest, whose sprite index is followed by its five lid frames.</summary>
    private const int VanillaChestSpriteIndex = 130;

    /// <summary>The prismatic shard, whose sprite provides the colour ramp.</summary>
    private const string PrismaticShardId = "(O)74";

    /// <summary>How many steps the colour ramp is sampled into.</summary>
    private const int RampSteps = 32;

    /// <summary>Colours dimmer or greyer than this are outlines or highlights, not part of the gradient.</summary>
    private const float MinRampBrightness = 0.2f;
    private const float MinRampSaturation = 0.2f;

    /// <summary>Used only if the shard sprite yields no usable colours.</summary>
    private static readonly Color[] FallbackRamp =
    {
        new(255, 110, 190),
        new(170, 110, 240),
        new(96, 150, 250),
        new(90, 220, 220),
        new(130, 240, 150),
        new(255, 230, 120)
    };

    public static Texture2D Build(IGameContentHelper content)
    {
        Texture2D source = content.Load<Texture2D>("TileSheets/Craftables");
        Color[] sourcePixels = new Color[source.Width * source.Height];
        source.GetData(sourcePixels);

        Color[] pixels = new Color[SheetWidth * FrameHeight];
        for (int frame = 0; frame < FrameCount; frame++)
            CopyFrame(sourcePixels, source.Width, source.Height, VanillaChestSpriteIndex + frame, pixels, frame);

        Recolor(pixels, BuildRamp());

        Texture2D texture = new(Game1.graphics.GraphicsDevice, SheetWidth, FrameHeight);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Copy one big craftable sprite out of a spritesheet, using the same math as the game.</summary>
    private static void CopyFrame(Color[] source, int sourceWidth, int sourceHeight, int spriteIndex, Color[] target, int targetFrame)
    {
        int columns = Math.Max(1, sourceWidth / FrameWidth);
        int left = spriteIndex % columns * FrameWidth;
        int top = spriteIndex / columns * FrameHeight;
        if (top + FrameHeight > sourceHeight || left + FrameWidth > sourceWidth)
            throw new InvalidOperationException($"Sprite index {spriteIndex} is outside the {sourceWidth}x{sourceHeight} spritesheet.");

        for (int y = 0; y < FrameHeight; y++)
        {
            for (int x = 0; x < FrameWidth; x++)
                target[(y * SheetWidth) + (targetFrame * FrameWidth) + x] = source[((top + y) * sourceWidth) + left + x];
        }
    }

    /// <summary>Replace the hue of every pixel while keeping its brightness, so the chest keeps its shading.</summary>
    private static void Recolor(Color[] pixels, Color[] ramp)
    {
        float brightest = 0f;
        foreach (Color pixel in pixels)
        {
            if (pixel.A > 0)
                brightest = Math.Max(brightest, GetBrightness(pixel));
        }

        if (brightest <= 0f)
            return;

        // the gradient runs diagonally across a single frame, so all six frames line up
        float span = (FrameWidth - 1) + (FrameHeight - 1);

        for (int y = 0; y < FrameHeight; y++)
        {
            for (int x = 0; x < SheetWidth; x++)
            {
                int i = (y * SheetWidth) + x;
                Color pixel = pixels[i];
                if (pixel.A == 0)
                    continue;

                int localX = x % FrameWidth;
                float position = (localX + (FrameHeight - 1 - y)) / span;
                Color hue = Sample(ramp, position);
                float value = GetBrightness(pixel) / brightest;

                pixels[i] = new Color(
                    (byte)Math.Clamp(hue.R * value, 0f, 255f),
                    (byte)Math.Clamp(hue.G * value, 0f, 255f),
                    (byte)Math.Clamp(hue.B * value, 0f, 255f),
                    pixel.A
                );
            }
        }
    }

    /// <summary>Read the colours out of the prismatic shard sprite and order them into a gradient.</summary>
    private static Color[] BuildRamp()
    {
        List<Color> colors = new();
        try
        {
            ParsedItemData shard = ItemRegistry.GetDataOrErrorItem(PrismaticShardId);
            Texture2D texture = shard.GetTexture();
            Rectangle area = shard.GetSourceRect();

            Color[] all = new Color[texture.Width * texture.Height];
            texture.GetData(all);

            HashSet<uint> seen = new();
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                {
                    Color pixel = all[(y * texture.Width) + x];
                    if (pixel.A == 0 || GetBrightness(pixel) < MinRampBrightness || GetSaturation(pixel) < MinRampSaturation)
                        continue;
                    if (seen.Add(pixel.PackedValue))
                        colors.Add(pixel);
                }
            }
        }
        catch (Exception ex)
        {
            ModEntry.Mon.Log($"Could not read the prismatic shard sprite, using the built-in colours: {ex.Message}", LogLevel.Warn);
        }

        if (colors.Count < 2)
            colors = new List<Color>(FallbackRamp);

        colors.Sort((left, right) => GetHue(left).CompareTo(GetHue(right)));

        // sample the palette into even steps, so the gradient stays smooth on a 16 pixel wide sprite
        Color[] ramp = new Color[RampSteps];
        for (int i = 0; i < RampSteps; i++)
        {
            float position = i / (float)(RampSteps - 1) * (colors.Count - 1);
            int low = (int)position;
            int high = Math.Min(low + 1, colors.Count - 1);
            ramp[i] = Color.Lerp(colors[low], colors[high], position - low);
        }

        return ramp;
    }

    private static Color Sample(Color[] ramp, float position)
    {
        float scaled = Math.Clamp(position, 0f, 1f) * (ramp.Length - 1);
        int low = (int)scaled;
        int high = Math.Min(low + 1, ramp.Length - 1);
        return Color.Lerp(ramp[low], ramp[high], scaled - low);
    }

    private static float GetBrightness(Color color)
    {
        return ((0.299f * color.R) + (0.587f * color.G) + (0.114f * color.B)) / 255f;
    }

    private static float GetSaturation(Color color)
    {
        int max = Math.Max(color.R, Math.Max(color.G, color.B));
        int min = Math.Min(color.R, Math.Min(color.G, color.B));
        return max == 0 ? 0f : (max - min) / (float)max;
    }

    private static float GetHue(Color color)
    {
        float r = color.R / 255f;
        float g = color.G / 255f;
        float b = color.B / 255f;
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float delta = max - min;

        if (delta <= 0f)
            return 0f;

        float hue;
        if (max == r)
            hue = (g - b) / delta % 6f;
        else if (max == g)
            hue = ((b - r) / delta) + 2f;
        else
            hue = ((r - g) / delta) + 4f;

        hue *= 60f;
        return hue < 0f ? hue + 360f : hue;
    }
}
