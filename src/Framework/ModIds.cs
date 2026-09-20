namespace PrismaticSorter.Framework;

/// <summary>Every identifier the mod uses. Single source of truth to keep asset edits, patches and engine in sync.</summary>
internal static class ModIds
{
    public const string UniqueId = "PhilippReichelt.PrismaticSorter";

    /// <summary>The unqualified item ID of the sorting chest.</summary>
    public const string ItemId = UniqueId + "_Chest";

    /// <summary>The qualified item ID (big craftable).</summary>
    public const string QualifiedItemId = "(BC)" + ItemId;

    /// <summary>The crafting recipe key in <c>Data/CraftingRecipes</c>.</summary>
    public const string RecipeKey = ItemId;

    /// <summary>The game content asset holding the chest spritesheet.</summary>
    public const string TextureAsset = "Mods/" + UniqueId + "/Chest";

    /// <summary>Marks a chest as one of ours.</summary>
    public const string SorterFlag = UniqueId + "/IsSorter";

    /// <summary>Set while the chest is actively moving items; drives the pulse animation on every client.</summary>
    public const string WorkingFlag = UniqueId + "/Working";

    /// <summary>Per-chest matching mode, see <see cref="SortMode"/>.</summary>
    public const string ModeKey = UniqueId + "/Mode";

    /// <summary>Spritesheet frame holding the white star silhouette drawn with a prismatic tint.</summary>
    public const int StarOverlayFrame = 6;
}
