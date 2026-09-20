using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>A button in the chest menu that switches how eagerly this one chest sorts.</summary>
internal class ModeButton
{
    private const int ButtonSize = 64;
    private const int StarScale = 5;

    private readonly IModHelper Helper;
    private readonly ModConfig Config;
    private readonly SorterRegistry Registry;

    private Rectangle Bounds;
    private bool Visible;

    public ModeButton(IModHelper helper, ModConfig config, SorterRegistry registry)
    {
        this.Helper = helper;
        this.Config = config;
        this.Registry = registry;
    }

    public void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        this.Visible = false;
        if (!TryGetSorterMenu(out ItemGrabMenu? menu, out Chest? chest))
            return;

        this.Bounds = GetBounds(menu!);
        this.Visible = true;

        SortMode mode = SortModeExtensions.ParseOrDefault(chest!.modData.TryGetValue(ModIds.ModeKey, out string? key) ? key : null, this.Config.GetDefaultMode());
        SpriteBatch batch = e.SpriteBatch;

        IClickableMenu.drawTextureBox(batch, Game1.mouseCursors, new Rectangle(384, 373, 18, 18), this.Bounds.X, this.Bounds.Y, this.Bounds.Width, this.Bounds.Height, Color.White, 4f, drawShadow: false);
        this.DrawStar(batch, mode);

        Vector2 cursor = this.Helper.Input.GetCursorPosition().GetScaledScreenPixels();
        if (this.Bounds.Contains((int)cursor.X, (int)cursor.Y))
        {
            string title = mode == SortMode.Category ? I18n.Mode_Category() : I18n.Mode_Exact();
            string hint = mode == SortMode.Category ? I18n.Mode_CategoryHint() : I18n.Mode_ExactHint();
            IClickableMenu.drawHoverText(batch, $"{title}\n{hint}\n\n{I18n.Mode_ClickToToggle()}", Game1.smallFont);
        }
    }

    public void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!this.Visible || (e.Button != SButton.MouseLeft && e.Button != SButton.ControllerA))
            return;
        if (!TryGetSorterMenu(out _, out Chest? chest))
            return;

        Vector2 cursor = e.Cursor.GetScaledScreenPixels();
        if (!this.Bounds.Contains((int)cursor.X, (int)cursor.Y))
            return;

        SortMode mode = SortModeExtensions.ParseOrDefault(chest!.modData.TryGetValue(ModIds.ModeKey, out string? key) ? key : null, this.Config.GetDefaultMode());
        SortMode next = mode == SortMode.Exact ? SortMode.Category : SortMode.Exact;
        chest.modData[ModIds.ModeKey] = next.ToKey();

        Game1.playSound("drumkit6");
        this.Registry.InvalidateIndexes();
        this.Helper.Input.Suppress(e.Button);
    }

    private void DrawStar(SpriteBatch batch, SortMode mode)
    {
        Rectangle source = ChestTexture.StarRect;
        if (source.Width == 0)
            return;

        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(ModIds.QualifiedItemId);
        Texture2D texture = data.GetTexture();

        int width = source.Width * StarScale;
        int height = source.Height * StarScale;
        Vector2 position = new(
            this.Bounds.X + ((this.Bounds.Width - width) / 2f),
            this.Bounds.Y + ((this.Bounds.Height - height) / 2f)
        );

        // dimmed while the chest only accepts exact matches, glowing once it also sorts by category
        Color tint = mode == SortMode.Category ? Utility.GetPrismaticColor() : new Color(120, 120, 120);
        batch.Draw(texture, position, source, tint, 0f, Vector2.Zero, StarScale, SpriteEffects.None, 1f);
    }

    private static Rectangle GetBounds(ItemGrabMenu menu)
    {
        int x = menu.xPositionOnScreen + menu.width;
        int y = menu.yPositionOnScreen + (menu.height / 2) - 84;

        foreach (ClickableTextureComponent? component in new[] { menu.colorPickerToggleButton, menu.fillStacksButton, menu.organizeButton })
        {
            if (component is null)
                continue;
            x = component.bounds.X;
            y = Math.Max(y, component.bounds.Bottom + 8);
        }

        return new Rectangle(x, y, ButtonSize, ButtonSize);
    }

    private static bool TryGetSorterMenu(out ItemGrabMenu? menu, out Chest? chest)
    {
        menu = null;
        chest = null;

        if (Game1.activeClickableMenu is not ItemGrabMenu found || found.context is not Chest candidate)
            return false;
        if (!SorterRegistry.IsSorter(candidate))
            return false;

        menu = found;
        chest = candidate;
        return true;
    }
}
