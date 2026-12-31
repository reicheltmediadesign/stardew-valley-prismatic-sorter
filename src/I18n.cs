using StardewModdingAPI;

namespace PrismaticSorter;

/// <summary>Typed access to the translations in i18n/.</summary>
internal static class I18n
{
    private static ITranslationHelper? Translations;

    public static void Init(ITranslationHelper translations)
    {
        Translations = translations;
    }

    private static string Get(string key)
    {
        return Translations?.Get(key) ?? key;
    }

    private static string Get(string key, object tokens)
    {
        return Translations?.Get(key, tokens) ?? key;
    }

    public static string Item_Name() => Get("item.name");
    public static string Item_Description() => Get("item.description");

    public static string Mode_Exact() => Get("mode.exact");
    public static string Mode_Category() => Get("mode.category");
    public static string Mode_ExactHint() => Get("mode.exact.hint");
    public static string Mode_CategoryHint() => Get("mode.category.hint");
    public static string Mode_ClickToToggle() => Get("mode.toggle");

    public static string Config_Speed() => Get("config.speed");
    public static string Config_SpeedDesc() => Get("config.speed.desc");
    public static string Config_Rules() => Get("config.rules");
    public static string Config_Targets() => Get("config.targets");
    public static string Config_Looks() => Get("config.looks");
    public static string Config_DefaultMode() => Get("config.defaultMode");
    public static string Config_DefaultModeDesc() => Get("config.defaultMode.desc");
    public static string Config_IncludeFridge() => Get("config.includeFridge");
    public static string Config_IncludeFridgeDesc() => Get("config.includeFridge.desc");
    public static string Config_IncludeJunimo() => Get("config.includeJunimo");
    public static string Config_IncludeJunimoDesc() => Get("config.includeJunimo.desc");
    public static string Config_IncludeMiniBin() => Get("config.includeMiniBin");
    public static string Config_IncludeMiniBinDesc() => Get("config.includeMiniBin.desc");
    public static string Config_AnyIndoor() => Get("config.anyIndoor");
    public static string Config_AnyIndoorDesc() => Get("config.anyIndoor.desc");
    public static string Config_AllowOnFarm() => Get("config.allowOnFarm");
    public static string Config_AllowOnFarmDesc() => Get("config.allowOnFarm.desc");
    public static string Config_MaxDistance() => Get("config.maxDistance");
    public static string Config_MaxDistanceDesc() => Get("config.maxDistance.desc");
    public static string Config_IgnoreColor() => Get("config.ignoreColor");
    public static string Config_IgnoreColorDesc() => Get("config.ignoreColor.desc");
    public static string Config_IgnoreNamed() => Get("config.ignoreNamed");
    public static string Config_IgnoreNamedDesc() => Get("config.ignoreNamed.desc");
    public static string Config_Pulse() => Get("config.pulse");
    public static string Config_OpenLid() => Get("config.openLid");
    public static string Config_Sound() => Get("config.sound");
    public static string Config_FlyingItem() => Get("config.flyingItem");
    public static string Config_FlightSeconds() => Get("config.flightSeconds");
    public static string Config_FlightSecondsDesc() => Get("config.flightSeconds.desc");
    public static string Config_Glow() => Get("config.glow");
    public static string Config_GlowDesc() => Get("config.glow.desc");
    public static string Config_GlowRadius() => Get("config.glowRadius");
    public static string Config_GlowRadiusDesc() => Get("config.glowRadius.desc");
    public static string Config_ChestGlow() => Get("config.chestGlow");
    public static string Config_ChestGlowDesc() => Get("config.chestGlow.desc");
    public static string Config_ChestGlowRadius() => Get("config.chestGlowRadius");
    public static string Config_ChestGlowRadiusDesc() => Get("config.chestGlowRadius.desc");
    public static string Config_RetrySeconds() => Get("config.retrySeconds");
    public static string Config_RetrySecondsDesc() => Get("config.retrySeconds.desc");
    public static string Config_DebugLogging() => Get("config.debugLogging");

    public static string Warn_PeerMissingMod(string player) => Get("warn.peerMissingMod", new { player });
}
