using AmongUs.Data;
using BetterAmongUs.Attributes;
using BetterAmongUs.Modules;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Commands;

[RegisterCommand]
internal sealed class CodeCommand : BaseCommand
{
    internal override string Name => "code";
    internal override string Description => "Copy the lobby code to the clipboard";

    internal override bool CanRunCommand(out string reason)
    {
        if (!GameState.IsOnlineGame)
        {
            reason = "Can only run in online games";
            return false;
        }

        return base.CanRunCommand(out reason);
    }

    internal override void Run()
    {
        string code = GameCode.IntToGameName(AmongUsClient.Instance.GameId);
        GUIUtility.systemCopyBuffer = code;

        // Don't show the code on screen in streamer mode
        CommandResultText(DataManager.Settings.Gameplay.StreamerMode
            ? "Copied the lobby code!"
            : $"Copied lobby code <color=#0dff00><b>{code}</b></color>!");
    }
}
