using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using BetterAmongUs.Generated;
using BetterAmongUs.Managers;

namespace BetterAmongUs.Modules.Support;

/// <summary>
/// Prevents a crash caused by the "UnlockCosmetics" setting in BeanWorks.
/// </summary>
/// <remarks>
/// With that setting on (or switched off mid-session), BeanWorks writes cosmetic IDs directly into game memory without
/// telling the garbage collector. The game then frees the text while it is still in use, and joining a lobby either
/// crashes or sends thousands of junk bytes, which the server answers with a "Hacking" kick.
/// Nothing is written while the setting is off from startup, so it is kept off.
/// </remarks>
internal static class BeanWorksCompat
{
    private const string BeanWorksGuid = "com.beanworks.amongus";

    private static ConfigEntry<bool>? _unlockCosmetics;

    /// <summary>
    /// Turns the setting off if BeanWorks is installed, and keeps it off.
    /// </summary>
    internal static void Initialize()
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(BeanWorksGuid, out var pluginInfo))
            return;

        if (pluginInfo.Instance is not BasePlugin plugin)
            return;

        if (!plugin.Config.TryGetEntry("Cosmetics", "UnlockCosmetics", out _unlockCosmetics))
            return;

        KeepDisabled();
        _unlockCosmetics.SettingChanged += (_, _) => KeepDisabled();
    }

    private static void KeepDisabled()
    {
        if (_unlockCosmetics == null || !_unlockCosmetics.Value)
            return;

        _unlockCosmetics.Value = false;
        BAUPlugin.Logger.Warning("Turned off UnlockCosmetics in BeanWorks because it crashes the game when joining lobbies", "BeanWorksCompat");
        BetterNotificationManager.Notify(TranslationStrings.BeanWorksCosmeticsDisabled.LocalizedString, 8f);
    }
}
