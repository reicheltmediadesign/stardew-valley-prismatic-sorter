using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;

namespace PrismaticSorter.Framework;

/// <summary>The host-side runtime state of one placed sorting chest. Nothing here is saved.</summary>
internal class SorterState
{
    private readonly ModConfig Config;

    public SorterState(GameLocation location, Chest chest, Vector2 tile, ModConfig config)
    {
        this.Location = location;
        this.Chest = chest;
        this.Tile = tile;
        this.Config = config;
    }

    public GameLocation Location { get; }
    public Chest Chest { get; }
    public Vector2 Tile { get; }

    /// <summary>Set once the chest no longer exists; the registry drops it on the next pass.</summary>
    public bool Dead { get; set; }

    /// <summary>Ticks left before the next item may move.</summary>
    public int CooldownTicks { get; set; }

    /// <summary>Items which found no target chest, keyed by item ID and quality.</summary>
    public HashSet<string> Rejected { get; } = new();

    /// <summary>A hash of the chest contents, used to notice that retrying makes sense again.</summary>
    public int LastSignature { get; set; }

    public uint LastRetryTick { get; set; }

    /// <summary>Whether the chest is currently in a sorting run (drives the pulse on every client).</summary>
    public bool Working { get; set; }

    /// <summary>Ticks without a move, used to end a sorting run without flicker.</summary>
    public int IdleTicks { get; set; }

    public TargetIndex? Index { get; set; }

    public uint IndexTick { get; set; }

    public SortMode Mode => SortModeExtensions.GetMode(this.Chest, this.Config);
}
