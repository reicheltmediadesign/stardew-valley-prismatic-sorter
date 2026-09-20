using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace PrismaticSorter.Framework;

/// <summary>Saves a texture to disk, optionally magnified, so pixel work can be reviewed outside the game.</summary>
internal static class TextureDump
{
    public static void SaveScaled(Texture2D texture, string path, int scale)
    {
        if (scale < 1)
            scale = 1;

        Color[] source = new Color[texture.Width * texture.Height];
        texture.GetData(source);

        int width = texture.Width * scale;
        int height = texture.Height * scale;
        Color[] target = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
                target[(y * width) + x] = source[((y / scale) * texture.Width) + (x / scale)];
        }

        using Texture2D scaled = new(Game1.graphics.GraphicsDevice, width, height);
        scaled.SetData(target);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using FileStream stream = File.Create(path);
        scaled.SaveAsPng(stream, width, height);
    }
}
