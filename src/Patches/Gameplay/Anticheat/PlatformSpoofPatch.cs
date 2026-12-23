using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Enums;
using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Utilities;
using HarmonyLib;
using InnerNet;
using System.Collections;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.Anticheat;

[HarmonyPatch]
internal static class PlatformSpoofPatch
{
    [HarmonyPatch(typeof(PlatformSpecificData), nameof(PlatformSpecificData.Deserialize))]
    [HarmonyPostfix]
    internal static void PlatformSpecificData_Deserialize_Postfix(PlatformSpecificData __instance)
    {
        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_Anticheat))
            return;

        if (!BAUConfigs.AntiCheat.Value || !GameState.IsVanillaServer)
            return;

        if (GameState.IsLobby)
        {
            AmongUsClient.Instance.StartCoroutine(CoPlatformSpecificDataDeserialize(__instance));
        }
    }

    private static IEnumerator CoPlatformSpecificDataDeserialize(PlatformSpecificData __instance)
    {
        yield return new WaitForSeconds(3.5f);

        var player = BAUPlugin.AllPlayerControls.FirstOrDefault(pc => pc.GetClient().PlatformData == __instance);

        if (player != null && __instance != null)
        {
            if (__instance.Platform == (Platforms)CustomPlatforms.Starlight)
            {
                yield break;
            }

            // Check Xbox/Windows store players for invalid platform ID length
            if (__instance.Platform is Platforms.StandaloneWin10 or Platforms.Xbox)
            {
                if (__instance.XboxPlatformId.ToString().Length is < 10 or > 16)
                {
                    // Invalid ID length, likely spoofing
                    player.ReportPlayer(ReportReasons.Cheating_Hacking);
                    BetterNotificationManager.NotifyAndWarn(player,
                        TranslationStrings.AntiCheat_HasBeenDetectedWithCheat.Format(TranslationStrings.AntiCheat_Reason_PlatformSpoofer),
                        AntiCheatFlags.Absolute
                    );
                    BAUPlugin.Logger.LogCheat($"{player.ExtendedData().RealName} {TranslationStrings.AntiCheat_Reason_PlatformSpoofer}: {__instance.XboxPlatformId}");
                }
            }

            // Check Playstation players for invalid platform ID length
            if (__instance.Platform is Platforms.Playstation)
            {
                if (__instance.PsnPlatformId.ToString().Length is < 14 or > 20)
                {
                    // Invalid ID length, likely spoofing
                    player.ReportPlayer(ReportReasons.Cheating_Hacking);
                    BetterNotificationManager.NotifyAndWarn(player,
                        TranslationStrings.AntiCheat_HasBeenDetectedWithCheat.Format(TranslationStrings.AntiCheat_Reason_PlatformSpoofer),
                        AntiCheatFlags.Absolute
                    );
                    BAUPlugin.Logger.LogCheat($"{player.ExtendedData().RealName} {TranslationStrings.AntiCheat_Reason_PlatformSpoofer}: {__instance.PsnPlatformId}");
                }
            }

            // Check for unknown or undefined platforms
            if (__instance.Platform is Platforms.Unknown || !Enum.IsDefined(__instance.Platform))
            {
                player.ReportPlayer(ReportReasons.Cheating_Hacking);
                BetterNotificationManager.NotifyAndWarn(player,
                    TranslationStrings.AntiCheat_HasBeenDetectedWithCheat.Format(TranslationStrings.AntiCheat_Reason_PlatformSpoofer),
                    AntiCheatFlags.Absolute
                );
            }
        }
    }
}