using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class TriggerbotSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Kick;
        public bool AlertDiscord { get; set; } = false;
        public int MaxDetectionsBeforeAction { get; set; } = 3;
        public int ReactionTimeThreshold { get; set; } = 50; // мс
    }

    internal class TriggerbotData
    {
        internal int lastEnemyVisibleTick;
        internal int fireTick;
        internal int detections;
    }

    /*
     * Module: Triggerbot
     * Purpose: Detect players who shoot immediately when enemy is visible (superhuman reaction time)
     * NOTE: Simplified version - full implementation requires crosshair target access
     */
    internal class Triggerbot : BaseModule
    {
        internal override string Name => "Triggerbot";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private readonly BaseConfig<TriggerbotSaveData> config;
        private readonly TriggerbotData[] playerData;

        internal Triggerbot() : base()
        {
            config = new BaseConfig<TriggerbotSaveData>("Triggerbot");
            playerData = new TriggerbotData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_triggerbot_enable", "Activates/Deactivates Triggerbot detection", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_triggerbot_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_triggerbot_detections", "Max detections before action", OnDetectionsCommand);
            CommandHandler.RegisterCommand("tbac_triggerbot_reaction", "Reaction time threshold in ms", OnReactionCommand);

            Globals.Log($"[TBAC] Triggerbot Initialized (Simplified)");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new TriggerbotData()
            {
                lastEnemyVisibleTick = 0,
                fireTick = 0,
                detections = 0
            };
        }

        internal override void OnPlayerHurt(PlayerData victim, PlayerData shooter, HitGroup_t hitgroup)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (shooter.IsBot) return;
            if (victim.IsBot) return;

            var data = playerData[shooter.Index];
            int serverTickCount = Server.TickCount;

            // Проверяем выстрел в голову сразу после появления врага
            // HitGroup_t.Head = 0
            if (hitgroup == 0)
            {
                int tickDiff = serverTickCount - data.lastEnemyVisibleTick;
                int reactionTimeMs = tickDiff * (1000 / 64);

                // Если реакция слишком быстрая (<50мс) — подозрительно
                if (reactionTimeMs < config.Config.ReactionTimeThreshold && reactionTimeMs >= 0 && tickDiff < 10)
                {
                    data.detections++;
                    Globals.Log($"[TBAC] {shooter.PlayerName}: Possible Triggerbot -> Reaction: {reactionTimeMs}ms ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                    if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                    {
                        string reason = $"Triggerbot -> Reaction time: {reactionTimeMs}ms (threshold: {config.Config.ReactionTimeThreshold}ms)";
                        OnPlayerDetected(shooter, reason);
                        data.detections = 0;
                    }
                }
            }

            // Обновляем время видимости врага
            data.lastEnemyVisibleTick = serverTickCount;
        }

        internal override void OnPlayerShoot(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var data = playerData[player.Index];
            data.fireTick = Server.TickCount;
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                var data = playerData[player.Index];
                data.detections = 0;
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

        [RequiresPermissions("@css/admin")]
        private void OnReactionCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!int.TryParse(command.ArgByIndex(1), out int reaction)) return;

            config.Config.ReactionTimeThreshold = reaction;
            config.Save();
        }
    }
}
