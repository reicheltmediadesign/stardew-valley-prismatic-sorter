using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>The visible and audible feedback of a sorting run.</summary>
internal class Effects
{
    /// <summary>How many update ticks a flying item takes to reach its chest.</summary>
    private const float FlightTicks = 30f;

    private readonly ModConfig Config;
    private readonly IReflectionHelper Reflection;
    private Multiplayer? MultiplayerCache;

    public Effects(ModConfig config, IReflectionHelper reflection)
    {
        this.Config = config;
        this.Reflection = reflection;
    }

    /// <summary>Called on the host after an item was moved into a target chest.</summary>
    public void OnItemSorted(SorterState state, Chest target, Vector2 targetTile, Item item)
    {
        state.Chest.shakeTimer = 50;

        if (this.Config.PlaySound)
            state.Location.playSound(this.Config.SoundName, state.Tile);

        if (this.Config.ShowFlyingItemAnimation)
            this.ShowFlyingItem(state.Location, state.Tile, targetTile, item);

        target.shakeTimer = 25;
    }

    public void OnWorkingChanged(SorterState state, bool working)
    {
        if (!this.Config.OpenLidWhileWorking)
            return;

        if (working)
            ChestLid.Open(state.Chest);
        else
            state.Chest.resetLidFrame();
    }

    private void ShowFlyingItem(GameLocation location, Vector2 fromTile, Vector2 toTile, Item item)
    {
        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId);
        Vector2 from = (fromTile * 64f) + new Vector2(16f, -8f);
        Vector2 to = (toTile * 64f) + new Vector2(16f, 8f);

        TemporaryAnimatedSprite sprite = new(data.TextureName, data.GetSourceRect(), from, flipped: false, alphaFade: 0.02f, Color.White)
        {
            scale = 2.5f,
            layerDepth = 1f,
            motion = (to - from) / FlightTicks,
            interval = FlightTicks * (1000f / 60f),
            animationLength = 1,
            totalNumberOfLoops = 0,
            rotationChange = 0.09f
        };

        // the engine only runs on the host, so the effect has to be pushed to everyone
        this.GetMultiplayer().broadcastSprites(location, sprite);
    }

    private Multiplayer GetMultiplayer()
    {
        return this.MultiplayerCache ??= this.Reflection.GetField<Multiplayer>(typeof(Game1), "multiplayer").GetValue();
    }
}
