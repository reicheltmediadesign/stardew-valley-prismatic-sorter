using System;
using PrismaticSorter.Framework;
using StardewModdingAPI;

namespace PrismaticSorter.Integrations;

/// <summary>Registers the config UI if Generic Mod Config Menu is installed.</summary>
internal static class GmcmIntegration
{
    public static void Register(IModHelper helper, IManifest manifest, ModConfig config, Action onSave)
    {
        IGenericModConfigMenuApi? api = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (api is null)
            return;

        api.Register(manifest, () => Reset(config), onSave);

        api.AddSectionTitle(manifest, I18n.Config_Speed);
        api.AddNumberOption(manifest, () => config.ItemsPerSecond, value => config.ItemsPerSecond = value, I18n.Config_Speed, I18n.Config_SpeedDesc, 0.25f, 10f, 0.25f);

        api.AddSectionTitle(manifest, I18n.Config_Rules);
        api.AddTextOption(
            manifest,
            () => config.DefaultModeForNewChests,
            value => config.DefaultModeForNewChests = value,
            I18n.Config_DefaultMode,
            I18n.Config_DefaultModeDesc,
            new[] { SortModeExtensions.ExactKey, SortModeExtensions.CategoryKey },
            value => value == SortModeExtensions.CategoryKey ? I18n.Mode_Category() : I18n.Mode_Exact()
        );
        api.AddNumberOption(manifest, () => config.RetrySeconds, value => config.RetrySeconds = value, I18n.Config_RetrySeconds, I18n.Config_RetrySecondsDesc, 1, 600, 5);

        api.AddSectionTitle(manifest, I18n.Config_Targets);
        api.AddBoolOption(manifest, () => config.IncludeFridge, value => config.IncludeFridge = value, I18n.Config_IncludeFridge, I18n.Config_IncludeFridgeDesc);
        api.AddBoolOption(manifest, () => config.IncludeJunimoChests, value => config.IncludeJunimoChests = value, I18n.Config_IncludeJunimo, I18n.Config_IncludeJunimoDesc);
        api.AddBoolOption(manifest, () => config.IncludeMiniShippingBins, value => config.IncludeMiniShippingBins = value, I18n.Config_IncludeMiniBin, I18n.Config_IncludeMiniBinDesc);
        api.AddBoolOption(manifest, () => config.AllowInAnyIndoorLocation, value => config.AllowInAnyIndoorLocation = value, I18n.Config_AnyIndoor, I18n.Config_AnyIndoorDesc);
        api.AddBoolOption(manifest, () => config.AllowOnFarm, value => config.AllowOnFarm = value, I18n.Config_AllowOnFarm, I18n.Config_AllowOnFarmDesc);
        api.AddNumberOption(manifest, () => config.MaxTargetDistance, value => config.MaxTargetDistance = value, I18n.Config_MaxDistance, I18n.Config_MaxDistanceDesc, 0, 200, 5);
        api.AddNumberOption(manifest, () => config.IgnoreChestsWithColor, value => config.IgnoreChestsWithColor = value, I18n.Config_IgnoreColor, I18n.Config_IgnoreColorDesc, 0, ChestExclusions.ColorCount - 1, 1);
        api.AddTextOption(manifest, () => config.IgnoreChestsNamed, value => config.IgnoreChestsNamed = value, I18n.Config_IgnoreNamed, I18n.Config_IgnoreNamedDesc);

        api.AddSectionTitle(manifest, I18n.Config_Looks);
        api.AddBoolOption(manifest, () => config.PulseWhileWorking, value => config.PulseWhileWorking = value, I18n.Config_Pulse);
        api.AddBoolOption(manifest, () => config.OpenLidWhileWorking, value => config.OpenLidWhileWorking = value, I18n.Config_OpenLid);
        api.AddBoolOption(manifest, () => config.PlaySound, value => config.PlaySound = value, I18n.Config_Sound);
        api.AddBoolOption(manifest, () => config.ShowFlyingItemAnimation, value => config.ShowFlyingItemAnimation = value, I18n.Config_FlyingItem);
        api.AddNumberOption(manifest, () => config.ItemFlightSeconds, value => config.ItemFlightSeconds = value, I18n.Config_FlightSeconds, I18n.Config_FlightSecondsDesc, 0.1f, 5f, 0.1f);
        api.AddBoolOption(manifest, () => config.GlowWhileFlying, value => config.GlowWhileFlying = value, I18n.Config_Glow, I18n.Config_GlowDesc);
        api.AddNumberOption(manifest, () => config.GlowRadius, value => config.GlowRadius = value, I18n.Config_GlowRadius, I18n.Config_GlowRadiusDesc, 0.1f, 5f, 0.1f);
        api.AddBoolOption(manifest, () => config.ChestGlow, value => config.ChestGlow = value, I18n.Config_ChestGlow, I18n.Config_ChestGlowDesc);
        api.AddNumberOption(manifest, () => config.ChestGlowRadius, value => config.ChestGlowRadius = value, I18n.Config_ChestGlowRadius, I18n.Config_ChestGlowRadiusDesc, 0.1f, 5f, 0.05f);
        api.AddBoolOption(manifest, () => config.DebugLogging, value => config.DebugLogging = value, I18n.Config_DebugLogging);
    }

    private static void Reset(ModConfig config)
    {
        ModConfig defaults = new();
        config.DefaultModeForNewChests = defaults.DefaultModeForNewChests;
        config.ItemsPerSecond = defaults.ItemsPerSecond;
        config.IncludeFridge = defaults.IncludeFridge;
        config.IncludeJunimoChests = defaults.IncludeJunimoChests;
        config.IncludeMiniShippingBins = defaults.IncludeMiniShippingBins;
        config.AllowInAnyIndoorLocation = defaults.AllowInAnyIndoorLocation;
        config.AllowOnFarm = defaults.AllowOnFarm;
        config.MaxTargetDistance = defaults.MaxTargetDistance;
        config.IgnoreChestsWithColor = defaults.IgnoreChestsWithColor;
        config.IgnoreChestsNamed = defaults.IgnoreChestsNamed;
        config.PulseWhileWorking = defaults.PulseWhileWorking;
        config.OpenLidWhileWorking = defaults.OpenLidWhileWorking;
        config.PlaySound = defaults.PlaySound;
        config.SoundName = defaults.SoundName;
        config.ShowFlyingItemAnimation = defaults.ShowFlyingItemAnimation;
        config.ItemFlightSeconds = defaults.ItemFlightSeconds;
        config.GlowWhileFlying = defaults.GlowWhileFlying;
        config.GlowRadius = defaults.GlowRadius;
        config.ChestGlow = defaults.ChestGlow;
        config.ChestGlowRadius = defaults.ChestGlowRadius;
        config.RetrySeconds = defaults.RetrySeconds;
        config.TargetRefreshSeconds = defaults.TargetRefreshSeconds;
        config.DebugLogging = defaults.DebugLogging;
    }
}
