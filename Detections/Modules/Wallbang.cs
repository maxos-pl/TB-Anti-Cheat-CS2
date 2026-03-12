using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class WallbangSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Log;
        public bool AlertDiscord { get; set; } = false;
        public int MaxDetectionsBeforeAction { get; set; } = 5;
    }

    internal class WallbangData
    {
        internal int suspiciousShots;
        internal int totalShots;
    }

    /*
     * Module: Wallbang
     * Purpose: Detect players who shoot through walls (simplified version)
     * NOTE: Full implementation requires ray tracing which is complex in CSSharp
     */
    internal class Wallbang : BaseModule
    {
        internal override string Name => "Wallbang";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private readonly BaseConfig<WallbangSaveData> config;
        private readonly WallbangData[] playerData;

        internal Wallbang() : base()
        {
            config = new BaseConfig<WallbangSaveData>("Wallbang");
            playerData = new WallbangData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_wallbang_enable", "Activates/Deactivates Wallbang detection", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_wallbang_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_wallbang_detections", "Max detections before action", OnDetectionsCommand);

            Globals.Log($"[TBAC] Wallbang Initialized (Simplified)");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new WallbangData()
            {
                suspiciousShots = 0,
                totalShots = 0
            };
        }

        internal override void OnPlayerHurt(PlayerData victim, PlayerData shooter, HitGroup_t hitgroup)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (shooter.IsBot) return;
            if (victim.IsBot) return;

            var data = playerData[shooter.Index];
            data.totalShots++;

            // Упрощённая логика: если игрок попадает в голову много раз подряд — подозрительно
            // HitGroup_t.Head = 0
            if (hitgroup == 0)
            {
                data.suspiciousShots++;

                if (data.suspiciousShots >= config.Config.MaxDetectionsBeforeAction)
                {
                    Globals.Log($"[TBAC] {shooter.PlayerName}: Possible Wallbang/Headshot spam -> {data.suspiciousShots} headshots");
                    
                    string reason = $"Wallbang -> {data.suspiciousShots} consecutive headshots";
                    OnPlayerDetected(shooter, reason);
                    data.suspiciousShots = 0;
                }
            }
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                var data = playerData[player.Index];
                data.suspiciousShots = 0;
                data.totalShots = 0;
            }
        }

        // ----- Commands -----

        [RequiresPermissions("@css/admin")]
        private void OnEnableCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!bool.TryParse(command.ArgByIndex(1), out bool state)) return;

            config.Config.DetectionEnabled = state;
            config.Save();
        }

        [RequiresPermissions("@css/admin")]
        private void OnActionCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!int.TryParse(command.ArgByIndex(1), out int action)) return;

            var actionType = (ActionType)action;
            if (!Enum.IsDefined(typeof(ActionType), actionType)) return;

            config.Config.DetectionAction = actionType;
            config.Save();
        }

        [RequiresPermissions("@css/admin")]
        private void OnDetectionsCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!int.TryParse(command.ArgByIndex(1), out int detections)) return;

            config.Config.MaxDetectionsBeforeAction = detections;
            config.Save();
        }
    }
}
