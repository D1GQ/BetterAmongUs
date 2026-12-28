using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using InnerNet;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterAmongUs.Patches.Client;

[HarmonyPatch]
internal static class ClientPatch
{
    private static GameObject? friendsButton;
    internal static void Unpatch()
    {
        if (friendsButton != null)
        {
            friendsButton.SetSpriteColors(Color.white);
        }
    }

    [HarmonyPatch(typeof(AccountTab), nameof(AccountTab.Awake))]
    [HarmonyPostfix]
    private static void AccountTab_Awake_Postfix(AccountTab __instance)
    {
        // Apply custom UI colors to the friends button
        friendsButton = __instance.signInStatusComponent.friendsButton;
        __instance.signInStatusComponent.friendsButton.SetUIColors();
    }

    [HarmonyPatch(typeof(SignInStatusComponent), nameof(SignInStatusComponent.SetOnline))]
    [HarmonyPrefix]
    private static bool SignInStatusComponent_SetOnline_Prefix()
    {
        // Newest supported version first, oldest last
        var supportedVersions = BAUPlugin.ModInfo.SupportedAmongUsVersions;
        if (!Version.TryParse(BAUPlugin.AppVersion, out var currentVersion))
            return true;

        if (currentVersion > new Version(supportedVersions.First()))
        {
            ShowUnsupportedVersionPopUp("above");
        }
        else if (currentVersion < new Version(supportedVersions.Last()))
        {
            ShowUnsupportedVersionPopUp("below");
        }

        return true;
    }

    private static void ShowUnsupportedVersionPopUp(string position)
    {
        var newest = BAUPlugin.ModInfo.SupportedAmongUsVersions.First();
        var oldest = BAUPlugin.ModInfo.SupportedAmongUsVersions.Last();
        var versionText = newest == oldest ? $"<b>{newest}</b>" : $"<b>{oldest}</b> - <b>{newest}</b>";

        Utils.ShowPopUp($"<size=200%>-= <color=#ff2200><b>Warning</b></color> =-</size>\n\n" +
            $"<size=125%><color=#0dff00>Better Better Among Us {BAUPlugin.ModInfo.VERSION_STRING}</color>\nsupports <color=#4f92ff>Among Us {versionText}</color>,\n" +
            $"<color=#4f92ff>Among Us <b>{BAUPlugin.AppVersion}</b></color> is {position} the supported versions!\n" +
            $"<color=#ae1700>You may encounter minor to game breaking bugs.</color></size>");
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    [HarmonyPostfix]
    private static void AmongUsClient_ExitGame_Postfix(DisconnectReasons reason)
    {
        // Hide custom loading bar when exiting game
        CustomLoadingBarManager.ToggleLoadingBar(false);

        BAUPlugin.Logger.Log($"Client has left game for: {Enum.GetName(reason)}", "AmongUsClientPatch");
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPrefix]
    private static void AmongUsClient_OnGameEnd_Prefix(AmongUsClient __instance)
    {
        // Preserve all player GameObjects during scene transitions
        __instance.StartCoroutine(CoMovePlayerData());
    }


    private static IEnumerator CoMovePlayerData()
    {
        foreach (var data in GameData.Instance.AllPlayers)
        {
            if (data == null || data.gameObject == null)
                continue;

            UnityEngine.Object.DontDestroyOnLoad(data.gameObject);
        }

        while (SceneManager.GetActiveScene().name == Constants.ONLINE_SCENE)
        {
            yield return null;
        }

        if (SceneManager.GetActiveScene().name == "EndGame")
        {
            foreach (var data in GameData.Instance.AllPlayers)
            {
                if (data == null || data.gameObject == null)
                    continue;

                SceneManager.MoveGameObjectToScene(data.gameObject, SceneManager.GetActiveScene());
            }
        }
        else
        {
            foreach (var data in GameData.Instance.AllPlayers)
            {
                if (data == null || data.gameObject == null)
                    continue;

                UnityEngine.Object.Destroy(data.gameObject);
            }
            GameData.Instance.AllPlayers.Clear();
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoStartGame))]
    [HarmonyPostfix]
    private static void AmongUsClient_CoStartGame_Postfix(AmongUsClient __instance)
    {
        // Censor in-game chat
        ChatPatch.CensorPlayerChats();

        // Start custom loading sequence
        if (!BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_CustomLoadingBar))
        {
            __instance.StartCoroutine(CoLoading());
        }
    }

    private static IEnumerator CoLoading()
    {
        // Show custom loading bar
        CustomLoadingBarManager.ToggleLoadingBar(true);

        // Run different loading logic for host vs client
        if (GameState.IsHost)
        {
            yield return CoLoadingHost();
        }
        else
        {
            yield return CoLoadingClient();
        }

        // Mark loading as complete and hide bar after delay
        CustomLoadingBarManager.SetLoadingPercent(100f, "Complete");
        yield return new WaitForSeconds(0.25f);
        CustomLoadingBarManager.ToggleLoadingBar(false);
    }

    private static IEnumerator CoLoadingHost()
    {
        var client = AmongUsClient.Instance.GetClient(AmongUsClient.Instance.ClientId);
        var clients = AmongUsClient.Instance.allClients;

        // Continue loading while there are unassigned roles
        while (BAUPlugin.AllPlayerControls.Count > 0 && BAUPlugin.AllPlayerControls.Any(pc => !pc.roleAssigned))
        {
            // Early exit if game ended during loading
            if (!GameState.IsInGame)
            {
                CustomLoadingBarManager.ToggleLoadingBar(false);
                yield break;
            }

            string loadingText = "Initializing Game";
            float progress = 0f;

            // Progress through different loading stages
            if (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
            {
                loadingText = "Starting Game Session";
                progress = 0.1f;
            }
            else if (LobbyBehaviour.Instance)
            {
                loadingText = "Loading";
                progress = 0.2f;
            }
            else if (!ShipStatus.Instance || AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid())
            {
                bool isShipLoading = AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid();

                loadingText = isShipLoading ? "Loading Ship Async" : "Spawning Ship";
                progress = isShipLoading ? 0.3f : 0.4f;
            }
            else if (BAUPlugin.AllPlayerControls.Any(player => !player.roleAssigned))
            {
                // Calculate role assignment progress
                int totalPlayers = BAUPlugin.AllPlayerControls.Count;
                int assignedPlayers = BAUPlugin.AllPlayerControls.Count(pc => pc.roleAssigned);
                float assignmentProgress = (float)assignedPlayers / Mathf.Max(1, totalPlayers);

                loadingText = $"Assigning Roles ({assignedPlayers}/{totalPlayers})";
                progress = 0.4f + 0.3f * assignmentProgress;
            }
            else if (!client.IsReady)
            {
                // Wait for other clients to be ready
                int readyClients = clients.CountIl2Cpp(c => c != null && c.Character != null && c.IsReady);
                int totalClients = clients.CountIl2Cpp(c => c != null && c.Character != null);

                loadingText = $"Waiting for Players ({readyClients}/{totalClients})";
                progress = 0.8f + 0.2f * readyClients / Mathf.Max(1, totalClients);
            }

            // Update loading bar with current progress
            int percent = Mathf.RoundToInt(progress * 100f);
            CustomLoadingBarManager.SetLoadingPercent(percent, loadingText);

            yield return null;
        }
    }

    private static IEnumerator CoLoadingClient()
    {
        var client = AmongUsClient.Instance.GetClient(AmongUsClient.Instance.ClientId);
        var clients = AmongUsClient.Instance.allClients;

        // Client loading logic (similar to host but with some differences)
        while (BAUPlugin.AllPlayerControls.Count > 0 && BAUPlugin.AllPlayerControls.Any(pc => !pc.roleAssigned))
        {
            // Switch to host logic if client becomes host mid-loading
            if (GameState.IsHost)
            {
                yield return CoLoadingHost();
                yield break;
            }

            if (!GameState.IsInGame)
            {
                CustomLoadingBarManager.ToggleLoadingBar(false);
                yield break;
            }

            string loadingText = "Initializing Game";
            float progress = 0;

            if (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
            {
                loadingText = "Starting Game Session";
                progress = 0.1f;
            }
            else if (LobbyBehaviour.Instance)
            {
                loadingText = "Loading";
                progress = 0.25f;
            }
            else if (!ShipStatus.Instance || AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid())
            {
                bool isShipLoading = AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid();

                loadingText = isShipLoading ? "Loading Ship Async" : "Spawning Ship";
                progress = isShipLoading ? 0.35f : 0.4f;
            }
            else if (!client.IsReady)
            {
                loadingText = "Finalizing Connection";
                progress = 0.75f;
            }
            else
            {
                // Wait for other players (including host) to be ready
                int readyClients = clients.CountIl2Cpp(c => c != null && c.Character != null && c.IsReady);
                int totalClients = clients.CountIl2Cpp(c => c != null && c.Character != null);

                loadingText = $"Waiting for Players ({readyClients}/{totalClients})";
                progress = 0.85f + 0.15f * readyClients / Mathf.Max(1, totalClients);
            }

            int percent = Mathf.RoundToInt(progress * 100f);
            CustomLoadingBarManager.SetLoadingPercent(percent, loadingText);

            yield return null;
        }
    }
}