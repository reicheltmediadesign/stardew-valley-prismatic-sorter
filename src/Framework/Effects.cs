using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>The visible and audible feedback of a sorting run.</summary>
internal class Effects
{
    /// <summary>How far a flying item turns on its way over, in radians.</summary>
    private const float FlightRotation = 2.7f;

    /// <summary>How much of its opacity a flying item loses on the way over.</summary>
    private const float FlightFade = 0.4f;

    /// <summary>Half the drawn size of a flying item, to put its light in its middle.</summary>
    private const float FlightHalfSize = 20f;

    private readonly ModConfig Config;
    private readonly IReflectionHelper Reflection;
    private readonly List<FlyingLight> Lights = new();
    private Multiplayer? MultiplayerCache;
    private int NextLightId;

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

    /// <summary>Let the light of each flying item follow it, and clean up once it has landed.</summary>
    public void Tick()
    {
        for (int i = this.Lights.Count - 1; i >= 0; i--)
        {
            FlyingLight light = this.Lights[i];
            if (--light.TicksLeft <= 0)
            {
                Utility.removeLightSource(light.Id);
                this.Lights.RemoveAt(i);
                continue;
            }

            Utility.repositionLightSource(light.Id, light.Sprite.Position + new Vector2(FlightHalfSize, FlightHalfSize));
        }
    }

    /// <summary>Drop every light, for instance when leaving the save.</summary>
    public void ClearLights()
    {
        foreach (FlyingLight light in this.Lights)
            Utility.removeLightSource(light.Id);
        this.Lights.Clear();
    }

    private void ShowFlyingItem(GameLocation location, Vector2 fromTile, Vector2 toTile, Item item)
    {
        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId);
        Vector2 from = (fromTile * 64f) + new Vector2(16f, -8f);
        Vector2 to = (toTile * 64f) + new Vector2(16f, 8f);
        float ticks = this.Config.GetFlightTicks();

        TemporaryAnimatedSprite sprite = new(data.TextureName, data.GetSourceRect(), from, flipped: false, alphaFade: FlightFade / ticks, Color.White)
        {
            scale = 2.5f,
            layerDepth = 1f,
            motion = (to - from) / ticks,
            interval = ticks * (1000f / 60f),
            animationLength = 1,
            totalNumberOfLoops = 0,
            rotationChange = FlightRotation / ticks
        };

        if (this.Config.GlowWhileFlying)
            this.AddLight(sprite, from, (int)ticks);

        // the engine only runs on the host, so the effect has to be pushed to everyone
        this.GetMultiplayer().broadcastSprites(location, sprite);
    }

    /// <summary>Give a flying item its own light source, the way a firefly carries one.</summary>
    private void AddLight(TemporaryAnimatedSprite sprite, Vector2 position, int ticks)
    {
        string id = $"{ModIds.UniqueId}/{this.NextLightId++}";
        float radius = this.Config.GlowRadius;

        sprite.lightId = id;
        sprite.lightRadius = radius;
        sprite.lightcolor = Color.White;

        Game1.currentLightSources[id] = new LightSource(id, LightSource.cauldronLight, position + new Vector2(FlightHalfSize, FlightHalfSize), radius, Color.White);
        this.Lights.Add(new FlyingLight(id, sprite, ticks));
    }

    private Multiplayer GetMultiplayer()
    {
        return this.MultiplayerCache ??= this.Reflection.GetField<Multiplayer>(typeof(Game1), "multiplayer").GetValue();
    }

    /// <summary>A light source travelling with a flying item.</summary>
    private class FlyingLight
    {
        public FlyingLight(string id, TemporaryAnimatedSprite sprite, int ticksLeft)
        {
            this.Id = id;
            this.Sprite = sprite;
            this.TicksLeft = ticksLeft;
        }

        public string Id { get; }
        public TemporaryAnimatedSprite Sprite { get; }
        public int TicksLeft { get; set; }
    }
}
