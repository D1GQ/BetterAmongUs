using HarmonyLib;
using BetterAmongUs.Modules;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay;

[HarmonyPatch]
internal static class EhtDleksPatch
{
    private const int DleksMapId = (int)MapNames.Dleks;

    private static void AddEhtDleksIcon(Il2CppSystem.Collections.Generic.List<MapIconByName> icons)
    {
        if (icons == null || icons.Count == 0)
            return;

        MapIconByName? skeldIcon = null;
        for (int i = 0; i < icons.Count; i++)
        {
            if (icons[i].Name == MapNames.Dleks)
                return;

            if (icons[i].Name == MapNames.Skeld)
                skeldIcon = icons[i];
        }

        if (skeldIcon == null)
            return;

        MapIconByName ehtDleks = new MapIconByName
        {
            Name = MapNames.Dleks,
            MapIcon = skeldIcon.MapIcon,
            MapImage = skeldIcon.MapImage,
            NameImage = skeldIcon.NameImage
        };
        icons.Insert(1, ehtDleks);
    }

    [HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SetupMapButtons))]
    [HarmonyPrefix]
    private static void GameOptionsMapPicker_SetupMapButtons_Prefix(GameOptionsMapPicker __instance)
    {
        AddEhtDleksIcon(__instance.AllMapIcons);
    }

    [HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SetupMapButtons))]
    [HarmonyPostfix]
    private static void GameOptionsMapPicker_SetupMapButtons_Postfix(GameOptionsMapPicker __instance)
    {
        for (int i = 0; i < __instance.mapButtons.Count; i++)
        {
            MapSelectButton button = __instance.mapButtons[i];
            if (button.MapID != DleksMapId)
                continue;

            for (int rendererIndex = 0; rendererIndex < button.MapIcon.Length; rendererIndex++)
                button.MapIcon[rendererIndex].flipX = true;

            break;
        }
    }

    [HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SelectMap), typeof(int))]
    [HarmonyPostfix]
    private static void GameOptionsMapPicker_SelectMapById_Postfix(GameOptionsMapPicker __instance)
    {
        SetPickerFlip(__instance);
    }

    [HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SelectMap), typeof(MapIconByName))]
    [HarmonyPostfix]
    private static void GameOptionsMapPicker_SelectMapByInfo_Postfix(GameOptionsMapPicker __instance)
    {
        SetPickerFlip(__instance);
    }

    private static void SetPickerFlip(GameOptionsMapPicker picker)
    {
        bool flip = picker.selectedMapId == DleksMapId;
        if (picker.MapImage != null)
            picker.MapImage.flipX = flip;
        if (picker.MapName != null)
            picker.MapName.flipX = flip;
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.MapChanged))]
    [HarmonyPrefix]
    private static bool CreateGameOptions_MapChanged_Prefix(CreateGameOptions __instance)
    {
        bool isEhtDleks = __instance.mapPicker.GetSelectedID() == DleksMapId;
        __instance.mapBanner.flipX = false;
        __instance.rendererBGCrewmates.flipX = false;
        SetHorizontalFlip(__instance.crewmatesContainer, isEhtDleks);

        if (!isEhtDleks)
            return true;

        __instance.mapBanner.sprite = __instance.mapBanners[0];
        __instance.rendererBGCrewmates.sprite = __instance.bgCrewmates[0];
        __instance.TurnOffCrewmates();
        __instance.currentCrewSprites = __instance.skeldCrewSprites;
        __instance.SetCrewmateGraphic(__instance.capacityOption.Value - 1f);
        __instance.SetMapTooltip(DleksMapId);
        return false;
    }

    private static void SetHorizontalFlip(Transform target, bool flip)
    {
        if (target == null)
            return;

        Vector3 scale = target.localScale;
        scale.x = Mathf.Abs(scale.x) * (flip ? -1f : 1f);
        target.localScale = scale;
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.SetMapTooltip))]
    [HarmonyPrefix]
    private static bool CreateGameOptions_SetMapTooltip_Prefix(CreateGameOptions __instance, int index)
    {
        if (index != DleksMapId)
            return true;

        if (__instance.changeTooltipCo != null)
            __instance.StopCoroutine(__instance.changeTooltipCo);

        __instance.tooltip.text =
            "ehT dlekS: The Skeld mirrored from left to right. Familiar rooms and corridors, now backwards.";
        return false;
    }

    [HarmonyPatch(typeof(MapSelectionGameSetting), nameof(MapSelectionGameSetting.GetValueString))]
    [HarmonyPrefix]
    private static bool MapSelectionGameSetting_GetValueString_Prefix(float value, ref string __result)
    {
        if (Mathf.RoundToInt(value) != DleksMapId || !GameState.DleksIsActive)
            return true;

        __result = "dlekS";
        return false;
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
    [HarmonyPriority(Priority.First)]
    [HarmonyPrefix]
    private static void GameStartManager_Start_Prefix(GameStartManager __instance)
    {
        AddEhtDleksIcon(__instance.AllMapIcons);
    }

    [HarmonyPatch(typeof(FreeplayPopover), nameof(FreeplayPopover.Awake))]
    [HarmonyPostfix]
    private static void FreeplayPopover_Awake_Postfix(FreeplayPopover __instance)
    {
        if (__instance.buttons == null)
            return;

        FreeplayPopoverButton? skeldButton = null;
        FreeplayPopoverButton? miraButton = null;
        FreeplayPopoverButton? polusButton = null;
        FreeplayPopoverButton? airshipButton = null;
        FreeplayPopoverButton? fungleButton = null;
        for (int i = 0; i < __instance.buttons.Length; i++)
        {
            FreeplayPopoverButton button = __instance.buttons[i];
            switch (button.Map)
            {
                case MapNames.Skeld:
                    skeldButton = button;
                    break;
                case MapNames.MiraHQ:
                    miraButton = button;
                    break;
                case MapNames.Polus:
                    polusButton = button;
                    break;
                case MapNames.Dleks:
                    return;
                case MapNames.Airship:
                    airshipButton = button;
                    break;
                case MapNames.Fungle:
                    fungleButton = button;
                    break;
            }
        }

        if (skeldButton == null || miraButton == null || polusButton == null ||
            airshipButton == null || fungleButton == null)
            return;

        FreeplayPopoverButton ehtDleksButton = UnityEngine.Object.Instantiate(
            fungleButton,
            fungleButton.transform.parent);

        ehtDleksButton.name = "EhtDleksButton";
        ehtDleksButton.map = MapNames.Dleks;
        ehtDleksButton.OnPressEvent = fungleButton.OnPressEvent;

        SpriteRenderer buttonRenderer = ehtDleksButton.GetComponent<SpriteRenderer>();
        buttonRenderer.sprite = skeldButton.GetComponent<SpriteRenderer>().sprite;
        buttonRenderer.flipX = true;

        Vector3 skeldPosition = skeldButton.transform.localPosition;
        Vector3 miraPosition = miraButton.transform.localPosition;
        Vector3 polusPosition = polusButton.transform.localPosition;
        Vector3 airshipPosition = airshipButton.transform.localPosition;
        Vector3 funglePosition = fungleButton.transform.localPosition;

        ehtDleksButton.transform.localPosition = miraPosition;
        miraButton.transform.localPosition = polusPosition;
        polusButton.transform.localPosition = airshipPosition;
        airshipButton.transform.localPosition = new Vector3(
            skeldPosition.x,
            funglePosition.y,
            funglePosition.z);
        fungleButton.transform.localPosition = new Vector3(
            miraPosition.x,
            funglePosition.y,
            funglePosition.z);

        __instance.buttons = __instance.buttons.AddItem(ehtDleksButton).ToArray();
    }

    [HarmonyPatch(typeof(AmongUsClient._CoStartGameHost_d__28), nameof(AmongUsClient._CoStartGameHost_d__28.MoveNext))]
    [HarmonyPrefix]
    private static void CoStartGameHost_MoveNext_Prefix(
        AmongUsClient._CoStartGameHost_d__28 __instance,
        out bool __state)
    {
        __state = false;
        if (!GameState.DleksIsActive)
            return;

        AmongUsClient client = __instance.__4__this;
        if (client == null || client.ShipPrefabs == null || client.ShipPrefabs.Count <= DleksMapId)
            return;

        (client.ShipPrefabs[0], client.ShipPrefabs[DleksMapId]) =
            (client.ShipPrefabs[DleksMapId], client.ShipPrefabs[0]);
        __state = true;
    }

    [HarmonyPatch(typeof(AmongUsClient._CoStartGameHost_d__28), nameof(AmongUsClient._CoStartGameHost_d__28.MoveNext))]
    [HarmonyFinalizer]
    private static Exception? CoStartGameHost_MoveNext_Finalizer(
        AmongUsClient._CoStartGameHost_d__28 __instance,
        bool __state,
        Exception? __exception)
    {
        if (__state)
        {
            AmongUsClient client = __instance.__4__this;
            if (client != null && client.ShipPrefabs != null && client.ShipPrefabs.Count > DleksMapId)
            {
                (client.ShipPrefabs[0], client.ShipPrefabs[DleksMapId]) =
                    (client.ShipPrefabs[DleksMapId], client.ShipPrefabs[0]);
            }
        }

        return __exception;
    }
}
