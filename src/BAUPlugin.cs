#pragma warning disable CS0162

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BetterAmongUs.Attributes;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.OptionItems;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.Network;
using BetterAmongUs.Patches.Client;
using BetterAmongUs.Patches.Gameplay.UI.Settings;
using BetterAmongUs.Utilities;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterAmongUs;

[BepInPlugin(ModInfo.PLUGIN_GUID, ModInfo.PLUGIN_NAME, ModInfo.VERSION)]
[BepInProcess(ModInfo.AmongUs.PROCESS_NAME)]
internal partial class BAUPlugin : BasePlugin
{
    /// <summary>
    /// Gets the BAUPlugin instance.
    /// </summary>
    internal static BAUPlugin? Instance { get; private set; }

    /// <summary>
    /// Gets the Harmony instance used for patching.
    /// </summary>
    internal static Harmony Harmony { get; } = new Harmony(ModInfo.PLUGIN_GUID);

    /// <summary>
    /// Gets the application version string.
    /// </summary>
    internal static string AppVersion => Application.version;

    /// <summary>
    /// Gets the Among Us version string from reference data.
    /// </summary>
    internal static string AmongUsVersion => ReferenceDataManager.Instance.Refdata.userFacingVersion;

    /// <summary>
    /// Gets platform-specific data.
    /// </summary>
    internal static PlatformSpecificData PlatformData => global::Constants.GetPlatformData();

    /// <summary>
    /// Gets the list of all PlayerControl instances.
    /// </summary>
    internal static List<PlayerControl> AllPlayerControls = [];

    /// <summary>
    /// Gets the list of all alive PlayerControl instances.
    /// </summary>
    internal static List<PlayerControl> AllAlivePlayerControls => [.. AllPlayerControls.Where(pc => pc.IsAlive())];

    /// <summary>
    /// Gets all DeadBody objects in the scene.
    /// </summary>
    internal static DeadBody[] AllDeadBodys => [.. UnityEngine.Object.FindObjectsOfType<DeadBody>()];

    /// <summary>
    /// Gets all Vent objects in the scene.
    /// </summary>
    internal static Vent[] AllVents => UnityEngine.Object.FindObjectsOfType<Vent>();

    /// <summary>
    /// Gets the BAU logger instance.
    /// </summary>
    internal static BAULogger Logger { get; private set; } = null!;

    /// <summary>
    /// Gets the BepInEx logger instance.
    /// </summary>
    private static ManualLogSource? _manualLogSource;

    /// <summary>
    /// Gets how many patch classes could not be applied to the running version of Among Us.
    /// </summary>
    internal static int FailedPatchCount { get; private set; }

    public override void Load()
    {
        Instance = this;
        SetupLogger();

        try
        {
            foreach (var listener in BepInEx.Logging.Logger.Listeners)
            {
                if (listener.GetType().Name.ToLower().Contains("Unity"))
                {
                    BepInEx.Logging.Logger.Listeners.Remove(listener);
                    break;
                }
            }

            if (!ModInfo.Starlight)
            {
                SetupConsole();
            }

            RegisterInIl2Cpp.Initialize();
            IL2CPPChainloader.Instance.Finished += OnChainloaderFinished;
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
        }
    }

    /// <summary>
    /// Runs when the BepInEx Chainloader has finished.
    /// </summary>
    private void OnChainloaderFinished()
    {
        if (BAUModdedSupportEvents.OnBAULoadEvent.InvokeAll(this).Any(b => b == false))
            return;

        BAUModdedSupportFlags.Initialize();
        BeanWorksCompat.Initialize();
        GithubAPI.Connect();
        BAUConfigs.LoadConfigs();
        BetterDataManager.Initialize();
        AudioOverrideManager.Initialize();
        Translator.Initialize();
        ApplyPatches();
        GameSettingsPatch.SetupSettings(true);
        BAUModdedSupportEvents.OnBAUOptionsLoadedEvent.InvokeAll([.. OptionItem.AllOptions.Cast<object>()]);
        AutoRegisterAttribute.Initialize();
        OutfitData.Initialize();
        SceneManager.add_sceneLoaded((Action<Scene, LoadSceneMode>)OnSceneLoaded);

        Logger.Log("Better Better Among Us successfully loaded!");

        string SupportedVersions = string.Join(" ", ModInfo.SupportedAmongUsVersions);
        Logger.Log($"{ModInfo.PLUGIN_NAME} {ModInfo.VERSION_STRING}-{ModInfo.BuildDate} - [{AppVersion} --> {SupportedVersions}] {Utils.GetPlatformName(PlatformData.Platform)}");
    }

    /// <summary>
    /// Applies every Harmony patch class on its own, so one patch that no longer matches
    /// the game after an Among Us update can't stop the rest of the mod from loading.
    /// </summary>
    private static void ApplyPatches()
    {
        FailedPatchCount = 0;

        foreach (var type in AccessTools.GetTypesFromAssembly(ModInfo.Assembly))
        {
            try
            {
                Harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception ex)
            {
                FailedPatchCount++;
                Logger.Error($"Could not fully apply {type.FullName}: {ex}", "Patches");
            }
        }

        if (FailedPatchCount > 0)
        {
            Logger.Warning($"{FailedPatchCount} patch class(es) failed on Among Us {AppVersion}, some features may not work", "Patches");
        }
    }

    /// <summary>
    /// Unloads the mod to switch to vanilla.
    /// </summary>
    internal void UnloadBAU()
    {
        ConsoleManager.DetachConsole();
        BetterNotificationManager.Detach();
        ClientPatch.Unpatch();
        Harmony.UnpatchAll();
        ModManager.Instance.ModStamp.gameObject.SetActive(false);
        SceneChanger.ChangeScene("MainMenu");
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode _)
    {
        if (AmongUsClient.Instance != null)
        {
            if (scene.name == AmongUsClient.Instance.MainMenuScene)
            {
                BAUModdedSupportFlags.ClearTempFlags();
            }
        }
    }

    /// <summary>
    /// Creates the logger. Runs on every platform, including Starlight where there is no console window.
    /// </summary>
    private static void SetupLogger()
    {
        _manualLogSource = BepInEx.Logging.Logger.CreateLogSource(ModInfo.PLUGIN_GUID);
        Logger = new BAULogger(_manualLogSource);

        try
        {
            Encryptor.Initialize();
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
        }
    }

    /// <summary>
    /// Sets up the console window for logging.
    /// </summary>
    private static void SetupConsole()
    {
        ConsoleManager.CreateConsole();
        ConsoleManager.ConfigPreventClose.Value = true;
        if (ConsoleManager.ConfigConsoleEnabled.Value) ConsoleManager.DetachConsole();
        ConsoleManager.ConfigConsoleEnabled.Value = false;
        ConsoleManager.SetConsoleTitle("Among Us - BBAU Console");
        var customLogListener = new CustomLogListener(Logger);
        BepInEx.Logging.Logger.Listeners.Add(customLogListener);
        ConsoleManager.SetConsoleColor(ConsoleColor.Green);
        ConsoleManager.ConsoleStream.WriteLine(".-------------------------------------------------------------.\r\n|  ____       _   _              ____       _   _             |\r\n| | __ )  ___| |_| |_ ___ _ __  | __ )  ___| |_| |_ ___ _ __  |\r\n| |  _ \\ / _ \\ __| __/ _ \\ '__| |  _ \\ / _ \\ __| __/ _ \\ '__| |\r\n| | |_) |  __/ |_| ||  __/ |    | |_) |  __/ |_| ||  __/ |    |\r\n| |____/ \\___|\\__|\\__\\___|_|    |____/ \\___|\\__|\\__\\___|_|    |\r\n|     _                                  _   _                |\r\n|    / \\   _ __ ___   ___  _ __   __ _  | | | |___            |\r\n|   / _ \\ | '_ ` _ \\ / _ \\| '_ \\ / _` | | | | / __|           |\r\n|  / ___ \\| | | | | | (_) | | | | (_| | | |_| \\__ \\           |\r\n| /_/   \\_\\_| |_| |_|\\___/|_| |_|\\__, |  \\___/|___/           |\r\n|                                |___/                        |\r\n'-------------------------------------------------------------'");
    }
}