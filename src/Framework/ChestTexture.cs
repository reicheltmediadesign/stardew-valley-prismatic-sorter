using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace PrismaticSorter.Framework;

/// <summary>Builds the sorting chest spritesheet at runtime from the vanilla chest sprite.</summary>
/// <remarks>
/// Deriving the sheet instead of shipping a PNG keeps the chest in sync with whatever texture pack the
/// player uses. The sheet is 7 frames wide: frame 0 is the chest body with the rainbow star baked in,
/// frames 1-5 are the vanilla lid animation, frame 6 is a white star silhouette which
/// <see cref="Patches.ChestDrawPatch"/> draws on top with a prismatic tint.
/// </remarks>
internal static class ChestTexture
{
    public const int FrameWidth = 16;
    public const int FrameHeight = 32;
    public const int FrameCount = 7;
    public const int SheetWidth = FrameWidth * FrameCount;

    /// <summary>The vanilla chest, whose sprite index is followed by its five lid frames.</summary>
    private const int VanillaChestSpriteIndex = 130;

    /// <summary>The frame holding the white star silhouette.</summary>
    private const int StarOverlayFrame = ModIds.StarOverlayFrame;

    /// <summary>Distance from the bottom of the chest to the bottom of the star, in sprite pixels.</summary>
    private const int StarBottomMargin = 4;

    private static readonly string[] StarShape =
    {
        "...X...",
        "..XXX..",
        "XXXXXXX",
        ".XXXXX.",
        "..XXX..",
        ".XX.XX.",
        "XX...XX"
    };

    /// <summary>One rainbow hue per star row, top to bottom.</summary>
    private static readonly Color[] StarRowColors =
    {
        new(255, 64, 64),
        new(255, 148, 48),
        new(255, 226, 64),
        new(96, 214, 84),
        new(64, 196, 226),
        new(86, 116, 232),
        new(176, 96, 226)
    };

    /// <summary>Where the star sits inside the overlay frame, in spritesheet pixels.</summary>
    public static Rectangle StarRect { get; private set; }

    public static Texture2D Build(IGameContentHelper content)
    {
        Texture2D source = content.Load<Texture2D>("TileSheets/Craftables");
        Color[] sourcePixels = new Color[source.Width * source.Height];
        source.GetData(sourcePixels);

        Color[] pixels = new Color[SheetWidth * FrameHeight];
        for (int frame = 0; frame < 6; frame++)
            CopyFrame(sourcePixels, source.Width, source.Height, VanillaChestSpriteIndex + frame, pixels, frame);

        Point star = GetStarOrigin(pixels);
        PaintStar(pixels, targetFrame: 0, star, colored: true);
        PaintStar(pixels, targetFrame: StarOverlayFrame, star, colored: false);
        StarRect = new Rectangle((StarOverlayFrame * FrameWidth) + star.X, star.Y, StarShape[0].Length, StarShape.Length);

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

    /// <summary>Find where the star goes: horizontally centred on the chest body, sitting on its lower front.</summary>
    private static Point GetStarOrigin(Color[] pixels)
    {
        int minX = FrameWidth, maxX = -1, maxY = -1;
        for (int y = 0; y < FrameHeight; y++)
        {
            for (int x = 0; x < FrameWidth; x++)
            {
                if (pixels[(y * SheetWidth) + x].A == 0)
                    continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < 0)
            return new Point(5, 21);

        int width = StarShape[0].Length;
        int height = StarShape.Length;
        int x0 = minX + ((maxX - minX + 1 - width) / 2);
        int y0 = maxY - StarBottomMargin - height + 1;
        return new Point(Math.Clamp(x0, 0, FrameWidth - width), Math.Clamp(y0, 0, FrameHeight - height));
    }

    private static void PaintStar(Color[] pixels, int targetFrame, Point origin, bool colored)
    {
        for (int row = 0; row < StarShape.Length; row++)
        {
            string line = StarShape[row];
            for (int column = 0; column < line.Length; column++)
            {
                if (line[column] != 'X')
                    continue;

                int x = (targetFrame * FrameWidth) + origin.X + column;
                int y = origin.Y + row;
                pixels[(y * SheetWidth) + x] = colored ? StarRowColors[row] : Color.White;
            }
        }
    }
}
