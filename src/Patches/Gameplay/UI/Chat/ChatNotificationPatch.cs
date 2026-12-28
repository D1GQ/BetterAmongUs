using BetterAmongUs.Modules.Support;
using HarmonyLib;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.UI.Chat;

[HarmonyPatch]
internal static class ChatNotificationPatch
{
    [HarmonyPatch(typeof(ChatNotification), nameof(ChatNotification.SetUp))]
    [HarmonyPostfix]
    private static void ChatNotification_SetUp_Postfix(ChatNotification __instance)
    {
        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_BetterPingTracker))
            return;

        // Reposition to top left. The position is measured from the middle of the screen, so work out where the
        // left edge is and leave enough room for the player icon, which hangs off the left side of the popup.
        const float hudHalfHeight = 3f;
        const float roomForPlayerIcon = 3.08f;
        float screenLeftEdge = -hudHalfHeight * Screen.width / Screen.height;

        __instance.transform.localScale = new Vector3(0.45f, 0.42f, 1f);
        var aspectPosition = __instance.GetComponent<AspectPosition>();
        aspectPosition.DistanceFromEdge = new Vector3(screenLeftEdge + roomForPlayerIcon, 0.3f, -40f);
        aspectPosition.AdjustPosition();
    }
}
