using CounterStrikeSharp.API.ValveConstants.Protobuf;
using TBAntiCheat.Detections;
using TBAntiCheat.Integration;

namespace TBAntiCheat.Core
{
    internal struct DetectionMetadata
    {
        internal BaseModule module;
        internal PlayerData player;
        internal DateTime time;
        internal string reason;
    }

    internal static class DetectionHandler
    {
        internal static void OnPlayerDetected(DetectionMetadata metadata)
        {
            // Добавляем статистику детекции
            var stats = Globals.GetOrCreatePlayerStats(metadata.player.Index);
            stats.AddDetection(metadata.module.Name);

            // Отправляем уведомление в Discord если включено
            if (metadata.module.AlertDiscord)
            {
                DiscordIntegration.SendDetectionAlert(metadata, metadata.player);
            }

            switch (metadata.module.ActionType)
            {
                case ActionType.None: 
                    return;

                case ActionType.Log:
                {
                    Globals.Log($"[TBAC] {metadata.player.Controller.PlayerName} подозревается в использовании {metadata.module.Name} ({metadata.reason})");
                    break;
                }

                case ActionType.Kick:
                {
                    Globals.Log($"[TBAC] {metadata.player.Controller.PlayerName} был кикнут за использование {metadata.module.Name} ({metadata.reason})");

                    metadata.player.Disconnect(NetworkDisconnectionReason.NETWORK_DISCONNECT_DISCONNECT_BY_SERVER);
                    break;
                }

                case ActionType.Ban:
                {
                    Globals.Log($"[TBAC] {metadata.player.Controller.PlayerName} был забанен за использование {metadata.module.Name} ({metadata.reason})");

                    _ = BanHandler.BanPlayerAsync(metadata.player, $"Использование {metadata.module.Name}", metadata.module.Name);
                    metadata.player.Disconnect(NetworkDisconnectionReason.NETWORK_DISCONNECT_DISCONNECT_BY_SERVER);
                    break;
                }
            }
        }
    }
}
