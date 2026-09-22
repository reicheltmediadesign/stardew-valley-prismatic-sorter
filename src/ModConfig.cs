using System;
using PrismaticSorter.Framework;

namespace PrismaticSorter;

/// <summary>The mod settings, stored in config.json.</summary>
internal class ModConfig
{
    /// <summary>The matching mode newly placed sorting chests start with.</summary>
    public string DefaultModeForNewChests { get; set; } = SortModeExtensions.ExactKey;

    /// <summary>How many items a sorting chest moves per second.</summary>
    public float ItemsPerSecond { get; set; } = 1.5f;

    /// <summary>Whether the farmhouse fridge counts as a target chest.</summary>
    public bool IncludeFridge { get; set; } = true;

    /// <summary>Whether Junimo chests count as target chests (their inventory is shared globally).</summary>
    public bool IncludeJunimoChests { get; set; }

    /// <summary>Whether mini-shipping bins count as target chests (their contents get sold overnight).</summary>
    public bool IncludeMiniShippingBins { get; set; }

    /// <summary>Whether the chest may be placed in any indoor location instead of farm buildings only.</summary>
    public bool AllowInAnyIndoorLocation { get; set; }

    /// <summary>Whether the chest may be placed outdoors on the farm, where it sorts into the chests standing there.</summary>
    public bool AllowOnFarm { get; set; } = true;

    /// <summary>How far a target chest may be from the sorter, in tiles. Zero means the whole room or farm.</summary>
    public int MaxTargetDistance { get; set; }

    /// <summary>Chests whose name contains this text are left alone. Empty to switch the rule off.</summary>
    public string IgnoreChestsNamed { get; set; } = "NO_PS";

    /// <summary>Chests with this colour from the vanilla picker are left alone. Zero (uncoloured) switches the rule off.</summary>
    public int IgnoreChestsWithColor { get; set; }

    /// <summary>Whether the chest pulses like a working machine while it sorts.</summary>
    public bool PulseWhileWorking { get; set; } = true;

    /// <summary>Whether the lid stays open while the chest sorts.</summary>
    public bool OpenLidWhileWorking { get; set; } = true;

    /// <summary>Whether to play a sound for each sorted item.</summary>
    public bool PlaySound { get; set; } = true;

    /// <summary>The sound cue played for each sorted item.</summary>
    public string SoundName { get; set; } = "dwop";

    /// <summary>Whether a sorted item visibly flies from the sorter to its target chest.</summary>
    public bool ShowFlyingItemAnimation { get; set; } = true;

    /// <summary>How long a sorted item takes to fly to its chest, in seconds.</summary>
    public float ItemFlightSeconds { get; set; } = 1.4f;

    /// <summary>Whether a flying item carries a light source, like a firefly at night.</summary>
    public bool GlowWhileFlying { get; set; } = true;

    /// <summary>How far the light of a flying item reaches, in tiles.</summary>
    public float GlowRadius { get; set; } = 1f;

    /// <summary>Whether a placed sorting chest gives off a faint light of its own.</summary>
    public bool ChestGlow { get; set; } = true;

    /// <summary>How far the light of a sorting chest reaches, in tiles.</summary>
    public float ChestGlowRadius { get; set; } = 0.75f;

    /// <summary>How often to retry items which previously found no target, in seconds.</summary>
    public int RetrySeconds { get; set; } = 30;

    /// <summary>How long a cached list of target chests stays valid, in seconds.</summary>
    public int TargetRefreshSeconds { get; set; } = 2;

    /// <summary>Whether to log each sorting decision.</summary>
    public bool DebugLogging { get; set; }

    /// <summary>The tick interval between two moved items.</summary>
    public int GetTicksPerItem()
    {
        return Math.Max(1, (int)Math.Round(60f / this.ItemsPerSecond));
    }

    /// <summary>How many update ticks a sorted item takes to reach its chest.</summary>
    public float GetFlightTicks()
    {
        return Math.Max(6f, this.ItemFlightSeconds * 60f);
    }

    /// <summary>The mode newly placed chests start with.</summary>
    public SortMode GetDefaultMode()
    {
        return SortModeExtensions.ParseOrDefault(this.DefaultModeForNewChests);
    }

    /// <summary>Pull all values back into their valid range.</summary>
    public void Clamp()
    {
        this.ItemsPerSecond = Math.Clamp(this.ItemsPerSecond, 0.25f, 10f);
        this.ItemFlightSeconds = Math.Clamp(this.ItemFlightSeconds, 0.1f, 5f);
        this.GlowRadius = Math.Clamp(this.GlowRadius, 0.1f, 5f);
        this.ChestGlowRadius = Math.Clamp(this.ChestGlowRadius, 0.1f, 5f);
        this.MaxTargetDistance = Math.Clamp(this.MaxTargetDistance, 0, 200);
        this.IgnoreChestsNamed = this.IgnoreChestsNamed?.Trim() ?? string.Empty;
        this.IgnoreChestsWithColor = Math.Clamp(this.IgnoreChestsWithColor, 0, ChestExclusions.ColorCount - 1);
        this.RetrySeconds = Math.Clamp(this.RetrySeconds, 1, 600);
        this.TargetRefreshSeconds = Math.Clamp(this.TargetRefreshSeconds, 1, 60);
        this.DefaultModeForNewChests = this.GetDefaultMode().ToKey();
        if (string.IsNullOrWhiteSpace(this.SoundName))
            this.SoundName = "dwop";
    }
}
