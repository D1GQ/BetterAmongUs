using AmongUs.InnerNet.GameDataMessages;
using BetterAmongUs.Attributes;
using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Enums;
using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Patches.Gameplay.UI.Settings;
using BetterAmongUs.Utilities;
using Hazel;
using InnerNet;
using System.Collections;

namespace BetterAmongUs.Modules.AntiCheat;

/// <summary>
/// Provides anti-cheat functionality for detecting and handling cheating behaviors.
/// </summary>
internal static class BetterAntiCheat
{
    /// <summary>
    /// Gets whether anti-cheat is enabled.
    /// </summary>
    internal static bool IsEnabled
    {
        get
        {
            if (GameState.IsModdedProtocol)
                return false;

            if (PlayerControl.LocalPlayer == null)
                return false;

            if (PlayerControl.LocalPlayer.Data == null)
                return false;

            return PlayerControl.LocalPlayer.Data.IsIncomplete == false;
        }
    }

    /// <summary>
    /// Updates anti-cheat checks for all players in the game.
    /// </summary>
    internal static void Update()
    {
        if (GameState.IsHost && GameState.IsInGame)
        {
            foreach (var player in BAUPlugin.AllPlayerControls)
            {
                if (BetterDataManager.Files.BetterDataFile.SickoData.Any(info => info.CheckPlayerData(player.Data)))
                {
                    string reason = TranslationStrings.AntiCheat_Reason_SickoMenuUser.LocalizedString;
                    string kickMessage = TranslationStrings.AntiCheat_KickMessage.Format(TranslationStrings.AntiCheat_ByAntiCheat, reason);
                    player.TryKick(true, kickMessage, true);
                }
                else if (BetterDataManager.Files.BetterDataFile.AUMData.Any(info => info.CheckPlayerData(player.Data)))
                {
                    string reason = TranslationStrings.AntiCheat_Reason_AUMUser.LocalizedString;
                    string kickMessage = TranslationStrings.AntiCheat_KickMessage.Format(TranslationStrings.AntiCheat_ByAntiCheat, reason);
                    player.TryKick(true, kickMessage, true);
                }
                else if (BetterDataManager.Files.BetterDataFile.KNData.Any(info => info.CheckPlayerData(player.Data)))
                {
                    string reason = TranslationStrings.AntiCheat_Reason_KNUser.LocalizedString;
                    string kickMessage = TranslationStrings.AntiCheat_KickMessage.Format(TranslationStrings.AntiCheat_ByAntiCheat, reason);
                    player.TryKick(true, kickMessage, true);
                }
                else if (BetterDataManager.Files.BetterDataFile.MMCData.Any(info => info.CheckPlayerData(player.Data)))
                {
                    string reason = TranslationStrings.AntiCheat_Reason_MMCUser.LocalizedString;
                    string kickMessage = TranslationStrings.AntiCheat_KickMessage.Format(TranslationStrings.AntiCheat_ByAntiCheat, reason);
                    player.TryKick(true, kickMessage, true);
                }
                else if (BetterDataManager.Files.BetterDataFile.CheatData.Any(info => info.CheckPlayerData(player.Data)))
                {
                    string reason = TranslationStrings.AntiCheat_Reason_KnownCheater.LocalizedString;
                    string kickMessage = TranslationStrings.AntiCheat_KickMessage.Format(TranslationStrings.AntiCheat_ByAntiCheat, reason);
                    player.TryKick(true, kickMessage, true);
                }
            }
        }
    }

    internal static IEnumerator CoHandleGameDataInner(InnerNetClient innerNetClient, MessageReader originalMessageReader, int msgNum, Il2CppSystem.Collections.IEnumerator original)
    {
        if (!IsEnabled || !BAUConfigs.AntiCheat.Value)
        {
            yield return original;
            yield break;
        }

        if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_Anticheat) || !BetterGameSettings.DetectInvalidRpcs.GetBool())
        {
            yield return original;
            yield break;
        }

        MessageReader messageReader = MessageReader.Get(originalMessageReader);

        NetId netId = NetId.InvalidNetId;
        RpcCalls rpcCall = (RpcCalls)byte.MaxValue;

        if (messageReader.Tag == (byte)GameDataTypes.RpcFlag)
        {
            netId = messageReader.ReadPackedUInt32();
            rpcCall = (RpcCalls)messageReader.ReadByte();

            if (innerNetClient.allObjects.AllObjectsFast.TryGetValue(netId, out var innerNetObject))
            {
                if (innerNetObject is PlayerControl player)
                {
                    if (CheckPlayerRpc(player, rpcCall, messageReader).HasFlag(AntiCheatFlags.Cancel))
                    {
                        yield break;
                    }
                }
                else if (innerNetObject is PlayerPhysics playerPhysics)
                {
                    if (CheckPlayerRpc(playerPhysics.myPlayer, rpcCall, messageReader).HasFlag(AntiCheatFlags.Cancel))
                    {
                        yield break;
                    }
                }

                var rpcHandler = RegisterRpcHandler.GetInstanceFromLookup(rpcCall);
                if (rpcHandler != null)
                {
                    MessageReader rpcHandlerMessageReader = MessageReader.Get(messageReader);
                    TranslationStrings.TranslationString translationReason = new();
                    AntiCheatFlags anticheatFlag = rpcHandler.TryCheckRpc(innerNetObject, rpcHandlerMessageReader, ref translationReason);

                    if (anticheatFlag.HasFlag(AntiCheatFlags.Cancel))
                    {
                        yield break;
                    }
                }
            }
        }

        yield return original;

        var gameDataHandler = RegisterGameDataHandler.GetInstanceFromLookup((GameDataTypes)messageReader.Tag);
        if (gameDataHandler != null)
        {
            gameDataHandler.Handle(messageReader);
        }

        if (messageReader.Tag == (byte)GameDataTypes.RpcFlag)
        {
            if (innerNetClient.allObjects.AllObjectsFast.TryGetValue(netId, out var innerNetObject))
            {
                var rpcHandler = RegisterRpcHandler.GetInstanceFromLookup(rpcCall);
                if (rpcHandler != null)
                {
                    rpcHandler.TryHandleRpc(innerNetObject, messageReader);
                }
            }
        }
    }

    /// <summary>
    /// Checks, notifies, and cancels invalid RPCs.
    /// </summary>
    /// <param name="player">The player who sent the RPC.</param>
    /// <param name="callId">The RPC call ID.</param>
    /// <param name="oldReader">The MessageReader containing RPC data.</param>
    /// <returns>True if the RPC should be processed, false if it should be canceled.</returns>
    internal static AntiCheatFlags CheckPlayerRpc(PlayerControl player, RpcCalls callId, MessageReader oldReader)
    {
        if (player == null || player.Data == null) return AntiCheatFlags.None;
        if (!IsEnabled || !BAUConfigs.AntiCheat.Value ||
            BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_Anticheat) || !BetterGameSettings.DetectInvalidRpcs.GetBool())
            return AntiCheatFlags.None;
        if (player.IsLocalPlayer() && player.IsHost())
            return AntiCheatFlags.None;

        MessageReader reader = MessageReader.Get(oldReader);

        if (TrustedRPCs((int)callId) != true && !player.IsHost())
        {
            BetterNotificationManager.NotifyAndWarn(player, $"Unregistered RPC received: {callId}", AntiCheatFlags.Low);
            reader.Recycle();
            return AntiCheatFlags.Cancel;
        }

        if (!player.IsHost())
        {
            if (callId is RpcCalls.SetTasks
            or RpcCalls.ExtendLobbyTimer
            or RpcCalls.CloseMeeting)
            {
                if (BetterNotificationManager.NotifyAndWarn(player, TranslationStrings.AntiCheat_InvalidHostRPC.Format(Enum.GetName(callId)), AntiCheatFlags.High))
                {
                    BAUPlugin.Logger.LogCheat($"{player.ExtendedData().RealName} {Enum.GetName((RpcCalls)callId)}: {!player.IsHost()}");
                }

                reader.Recycle();
                return AntiCheatFlags.Cancel;
            }
        }

        if (GameState.IsInGamePlay)
        {
            if (callId is RpcCalls.SetColor
                or RpcCalls.SetHatStr
                or RpcCalls.SetSkinStr
                or RpcCalls.SetVisorStr
                or RpcCalls.SetPetStr
                or RpcCalls.SetNamePlateStr)
            {
                if (BetterNotificationManager.NotifyAndWarn(player, TranslationStrings.AntiCheat_InvalidSetRPC.Format(Enum.GetName(callId)), AntiCheatFlags.Medium))
                {
                    BAUPlugin.Logger.LogCheat($"{player.ExtendedData().RealName} {Enum.GetName(callId)}: {GameState.IsInGamePlay}");
                }

                reader.Recycle();
                return AntiCheatFlags.Cancel;
            }
        }

        if (GameState.IsInGame && GameState.IsLobby)
        {
            if (callId is RpcCalls.StartMeeting
                or RpcCalls.ReportDeadBody
                or RpcCalls.SendChatNote
                or RpcCalls.CloseMeeting
                or RpcCalls.Exiled
                or RpcCalls.CastVote
                or RpcCalls.ClearVote
                or RpcCalls.SetRole
                or RpcCalls.ClimbLadder
                or RpcCalls.UsePlatform
                or RpcCalls.UseZipline
                or RpcCalls.CompleteTask
                or RpcCalls.BootFromVent
                or RpcCalls.EnterVent
                or RpcCalls.ExitVent
                or RpcCalls.CloseDoorsOfType
                or RpcCalls.CheckMurder
                or RpcCalls.MurderPlayer
                or RpcCalls.CheckShapeshift
                or RpcCalls.Shapeshift
                or RpcCalls.RejectShapeshift
                or RpcCalls.CheckProtect
                or RpcCalls.ProtectPlayer
                or RpcCalls.CheckAppear
                or RpcCalls.StartAppear
                or RpcCalls.CheckVanish
                or RpcCalls.StartVanish)
            {
                if (BetterNotificationManager.NotifyAndWarn(player, TranslationStrings.AntiCheat_InvalidLobbyRPC.Format(Enum.GetName(callId)), AntiCheatFlags.High))
                {
                    BAUPlugin.Logger.LogCheat($"{player.ExtendedData().RealName} {Enum.GetName(callId)}: {GameState.IsInGame} && {GameState.IsLobby}");
                }

                reader.Recycle();
                return AntiCheatFlags.Cancel;
            }
        }

        reader.Recycle();

        return AntiCheatFlags.None;
    }

    /// <summary>
    /// Checks if an RPC ID is from a known/trusted RPC enumeration.
    /// </summary>
    /// <param name="RPCId">The RPC ID to check.</param>
    /// <returns>True if the RPC ID is from a known enumeration, false otherwise.</returns>
    private static bool TrustedRPCs(int RPCId)
    {
        foreach (RpcCalls rpc in Enum.GetValues(typeof(RpcCalls)))
            if ((byte)rpc == RPCId || unchecked((byte)rpc) == RPCId || unchecked((byte)(short)rpc) == RPCId)
                return true;
        foreach (CustomRpc rpc in Enum.GetValues(typeof(CustomRpc)))
            if ((byte)rpc == RPCId || unchecked((byte)rpc) == RPCId || unchecked((byte)(short)rpc) == RPCId)
                return true;

        return false;
    }
}