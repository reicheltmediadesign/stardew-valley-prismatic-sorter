using HarmonyLib;
using PrismaticSorter.Commands;
using PrismaticSorter.Framework;
using PrismaticSorter.Integrations;
using PrismaticSorter.Patches;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PrismaticSorter;

/// <summary>The mod entry point.</summary>
public class ModEntry : Mod
{
    /// <summary>The mod settings. Static because the Harmony patches are static too.</summary>
    internal static ModConfig Config { get; private set; } = new();

    internal static IMonitor Mon { get; private set; } = null!;

    /// <summary>The tracked sorting chests, or null outside a save or on a farmhand.</summary>
    internal static SorterRegistry? Registry { get; private set; }

    private AssetManager Assets = null!;
    private SorterRegistry Sorters = null!;
    private SortingEngine Engine = null!;
    private ModeButton Button = null!;
    private Effects Effects = null!;
    private ChestGlow Glow = null!;

    public override void Entry(IModHelper helper)
    {
        Mon = this.Monitor;
        I18n.Init(helper.Translation);

        Config = helper.ReadConfig<ModConfig>();
        Config.Clamp();

        this.Assets = new AssetManager(helper, Config);
        this.Sorters = new SorterRegistry(Config);
        Registry = this.Sorters;
        this.Effects = new Effects(Config, helper.Reflection);
        this.Glow = new ChestGlow(Config);
        this.Engine = new SortingEngine(Config, this.Sorters, this.Effects, this.Monitor);
        this.Button = new ModeButton(helper, Config, this.Sorters);

        new Commands.DebugCommands(helper, this.Monitor, Config, this.Sorters, this.Engine, this.Assets).Register();

        helper.Events.Content.AssetRequested += this.Assets.OnAssetRequested;
        helper.Events.Content.AssetsInvalidated += this.Assets.OnAssetsInvalidated;
        helper.Events.Content.LocaleChanged += this.Assets.OnLocaleChanged;

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.Saving += this.OnSaving;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;

        helper.Events.World.ObjectListChanged += this.OnObjectListChanged;
        helper.Events.World.BuildingListChanged += this.OnBuildingListChanged;

        helper.Events.Display.RenderedActiveMenu += this.Button.OnRenderedActiveMenu;
        helper.Events.Input.ButtonPressed += this.Button.OnButtonPressed;

        helper.Events.Multiplayer.PeerConnected += this.OnPeerConnected;

        this.ApplyPatches();
    }

    private void ApplyPatches()
    {
        Harmony harmony = new(this.ModManifest.UniqueID);
        PlacementPatches.Apply(harmony, this.Monitor);
        ChestDrawPatch.Apply(harmony, this.Monitor);
        MenuPatches.Apply(harmony, this.Monitor);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        GmcmIntegration.Register(this.Helper, this.ModManifest, Config, this.OnConfigSaved);
    }

    private void OnConfigSaved()
    {
        Config.Clamp();
        this.Helper.WriteConfig(Config);
        this.Helper.GameContent.InvalidateCache("Data/BigCraftables");
        this.Helper.GameContent.InvalidateCache("Data/CraftingRecipes");
        this.Sorters.InvalidateIndexes();
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        this.Sorters.RebuildAll();

        // clear any working flag left behind by an older version or a crash
        this.Engine.StopAll();
        foreach (SorterState state in this.Sorters.Snapshot())
            state.Chest.modData.Remove(ModIds.WorkingFlag);
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (Context.IsMainPlayer)
            this.Sorters.RebuildAll();

        Game1.player.craftingRecipes.TryAdd(ModIds.RecipeKey, 0);
    }

    private void OnSaving(object? sender, SavingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        this.Engine.StopAll();
        foreach (SorterState state in this.Sorters.Snapshot())
            state.Chest.modData.Remove(ModIds.WorkingFlag);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.Sorters.Clear();
        this.Effects.ClearLights();
        this.Glow.Clear();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        this.Effects.Tick();
        this.Glow.Tick(e.Ticks);

        if (Context.IsMainPlayer)
            this.Engine.Tick(e.Ticks);
    }

    private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        this.Sorters.RescanLocation(e.Location);
        this.Sorters.InvalidateIndexes(e.Location);
    }

    private void OnBuildingListChanged(object? sender, BuildingListChangedEventArgs e)
    {
        if (Context.IsMainPlayer)
            this.Sorters.RebuildAll();
    }

    private void OnPeerConnected(object? sender, PeerConnectedEventArgs e)
    {
        foreach (IMultiplayerPeerMod mod in e.Peer.Mods)
        {
            if (mod.ID == this.ModManifest.UniqueID)
                return;
        }

        this.Monitor.Log(I18n.Warn_PeerMissingMod(Game1.GetPlayer(e.Peer.PlayerID, onlyOnline: true)?.Name ?? e.Peer.PlayerID.ToString()), LogLevel.Warn);
    }
}
