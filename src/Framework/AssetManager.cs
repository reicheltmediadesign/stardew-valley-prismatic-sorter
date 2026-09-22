using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.BigCraftables;

namespace PrismaticSorter.Framework;

/// <summary>Adds the chest item, its crafting recipe and its spritesheet to the game data.</summary>
internal class AssetManager
{
    /// <summary>50 wood, 5 iridium bars, 1 prismatic shard.</summary>
    private const string RecipeIngredients = "388 50 337 5 74 1";

    private readonly IModHelper Helper;
    private readonly ModConfig Config;

    public AssetManager(IModHelper helper, ModConfig config)
    {
        this.Helper = helper;
        this.Config = config;
    }

    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(ModIds.TextureAsset))
        {
            e.LoadFrom(() => (object)ChestTexture.Build(this.Helper.GameContent), AssetLoadPriority.Exclusive);
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, BigCraftableData> data = asset.AsDictionary<string, BigCraftableData>().Data;
                data[ModIds.ItemId] = new BigCraftableData
                {
                    Name = "Prismatic Sorter",
                    DisplayName = I18n.Item_Name(),
                    Description = I18n.Item_Description(),
                    Price = 0,
                    Fragility = 0,
                    CanBePlacedOutdoors = this.Config.AllowOnFarm,
                    CanBePlacedIndoors = true,
                    IsLamp = false,
                    Texture = ModIds.TextureAsset,
                    SpriteIndex = 0,
                    ContextTags = new List<string> { "chest_item", "prismatic_sorter_item" }
                };
            });
            return;
        }

        if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, string> data = asset.AsDictionary<string, string>().Data;
                data[ModIds.RecipeKey] = $"{RecipeIngredients}/Home/{ModIds.ItemId} 1/true/default/{I18n.Item_Name()}";
            });
        }
    }

    /// <summary>Rebuild our data when the language changes or the vanilla chest sprite is replaced.</summary>
    public void OnAssetsInvalidated(object? sender, AssetsInvalidatedEventArgs e)
    {
        foreach (IAssetName name in e.NamesWithoutLocale)
        {
            if (name.IsEquivalentTo("TileSheets/Craftables"))
            {
                this.Helper.GameContent.InvalidateCache(ModIds.TextureAsset);
                return;
            }
        }
    }

    public void OnLocaleChanged(object? sender, LocaleChangedEventArgs e)
    {
        this.Helper.GameContent.InvalidateCache("Data/BigCraftables");
        this.Helper.GameContent.InvalidateCache("Data/CraftingRecipes");
    }

    /// <summary>Dump the generated spritesheet to a PNG for inspection.</summary>
    public void DumpTexture(string path, int scale)
    {
        Texture2D texture = this.Helper.GameContent.Load<Texture2D>(ModIds.TextureAsset);
        TextureDump.SaveScaled(texture, path, scale);
    }
}
