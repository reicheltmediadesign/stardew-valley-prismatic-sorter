using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using PrismaticSorter.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Objects;

namespace PrismaticSorter.Commands;

/// <summary>SMAPI console commands used while developing and for troubleshooting.</summary>
internal class DebugCommands
{
    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;
    private readonly ModConfig Config;
    private readonly SorterRegistry Registry;
    private readonly SortingEngine Engine;
    private readonly AssetManager Assets;

    public DebugCommands(IModHelper helper, IMonitor monitor, ModConfig config, SorterRegistry registry, SortingEngine engine, AssetManager assets)
    {
        this.Helper = helper;
        this.Monitor = monitor;
        this.Config = config;
        this.Registry = registry;
        this.Engine = engine;
        this.Assets = assets;
    }

    public void Register()
    {
        this.Helper.ConsoleCommands.Add("ps_give", "Add a Prismatic Sorter to your inventory. Usage: ps_give [count]", this.Give);
        this.Helper.ConsoleCommands.Add("ps_info", "Show where you are and which sorting chests are tracked.", this.Info);
        this.Helper.ConsoleCommands.Add("ps_step", "Move one item in every sorting chest in this location, ignoring the timer.", this.Step);
        this.Helper.ConsoleCommands.Add("ps_dump_texture", "Save the generated spritesheet as a PNG. Usage: ps_dump_texture [scale]", this.DumpTexture);
        this.Helper.ConsoleCommands.Add("ps_convert_all", "Turn every sorting chest back into a plain wooden chest.", this.ConvertAll);
    }

    private void Give(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Error);
            return;
        }

        int count = args.Length > 0 && int.TryParse(args[0], out int parsed) ? Math.Clamp(parsed, 1, 99) : 1;
        Item item = ItemRegistry.Create(ModIds.QualifiedItemId, count);
        Game1.player.addItemByMenuIfNecessary(item);
        this.Monitor.Log($"Added {count}x {item.DisplayName}.", LogLevel.Info);
    }

    private void Info(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Error);
            return;
        }

        GameLocation location = Game1.currentLocation;
        this.Monitor.Log($"Location: {location.NameOrUniqueName} ({location.GetType().FullName})", LogLevel.Info);
        this.Monitor.Log($"  IsOutdoors={location.IsOutdoors}, IsFarmGround={LocationRules.IsFarmGround(location)}, IsGreenhouse={location.IsGreenhouse}, ParentBuilding={location.ParentBuilding?.buildingType.Value ?? "none"}", LogLevel.Info);
        this.Monitor.Log($"  Placement allowed here: {LocationRules.IsAllowedLocation(location, this.Config)}", LogLevel.Info);
        this.Monitor.Log($"Tracked sorting chests: {this.Registry.Count}", LogLevel.Info);

        foreach (SorterState state in this.Registry.Snapshot())
        {
            if (state.Location != location)
                continue;

            IInventory items = state.Chest.GetItemsForPlayer();
            int filled = 0;
            foreach (Item? item in items)
            {
                if (item is not null)
                    filled++;
            }

            this.Monitor.Log($"  {state.Tile}: mode={state.Mode}, working={state.Working}, workingFlagInModData={state.Chest.modData.ContainsKey(ModIds.WorkingFlag)}, items={filled}, rejected={state.Rejected.Count}, cooldown={state.CooldownTicks}", LogLevel.Info);
        }

        TargetIndex index = TargetIndex.Build(location, this.Config, Game1.player.Tile);
        this.Monitor.Log($"Target chests within range of you: {index.Entries.Count}", LogLevel.Info);

        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
        {
            if (pair.Value is not Chest chest || SorterRegistry.IsSorter(chest))
                continue;

            string excluded = ChestExclusions.IsExcluded(chest, this.Config) ? " -- ignored by every sorter" : "";
            this.Monitor.Log($"  {pair.Key}: colour={ChestExclusions.GetColorIndex(chest)}, name=\"{ChestExclusions.GetName(chest)}\"{excluded}", LogLevel.Info);
        }
    }

    private void Step(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Error);
            return;
        }

        int moved = 0;
        foreach (SorterState state in this.Registry.Snapshot())
        {
            if (state.Location != Game1.currentLocation)
                continue;
            if (this.Engine.Step(state, (uint)Game1.ticks))
                moved++;
        }

        this.Monitor.Log($"Moved an item in {moved} chest(s).", LogLevel.Info);
    }

    private void DumpTexture(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first, so the game content is available.", LogLevel.Error);
            return;
        }

        int scale = args.Length > 0 && int.TryParse(args[0], out int parsed) ? Math.Clamp(parsed, 1, 32) : 8;
        string path = Path.Combine(this.Helper.DirectoryPath, "spritesheet-preview.png");
        this.Assets.DumpTexture(path, scale);
        this.Monitor.Log($"Wrote {path} at {scale}x.", LogLevel.Info);
    }

    private void ConvertAll(string command, string[] args)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
        {
            this.Monitor.Log("Load a save as the main player first.", LogLevel.Error);
            return;
        }

        int converted = 0;
        Utility.ForEachLocation(location =>
        {
            List<Vector2> tiles = new();
            foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
            {
                if (pair.Value is Chest chest && SorterRegistry.IsSorter(chest))
                    tiles.Add(pair.Key);
            }

            foreach (Vector2 tile in tiles)
            {
                Chest old = (Chest)location.Objects[tile];
                Chest replacement = new(playerChest: true, tile, "130");
                foreach (Item? item in old.GetItemsForPlayer())
                {
                    if (item is not null)
                        replacement.GetItemsForPlayer().Add(item);
                }

                location.Objects[tile] = replacement;
                converted++;
            }

            return true;
        });

        this.Registry.RebuildAll();
        this.Monitor.Log($"Converted {converted} sorting chest(s) into plain chests.", LogLevel.Info);
    }
}
