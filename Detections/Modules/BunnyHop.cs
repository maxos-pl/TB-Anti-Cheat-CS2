using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class BunnyHopSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Log;
        public bool AlertDiscord { get; set; } = false;
        public int MaxDetectionsBeforeAction { get; set; } = 10;
        public int PerfectBhopThreshold { get; set; } = 5; // Количество идеальных бханов подряд
    }

    internal class BunnyHopData
    {
        internal int perfectBhops;
        internal int totalJumps;
        internal int lastGroundTick;
        internal int lastJumpTick;
        internal int detections;
        internal List<int> jumpTickHistory = new();
    }

    /*
     * Module: Bunny Hop
     * Purpose: Detect players that do tick-perfect bunny hops consistently
     * NOTE: Detects players who jump on the exact tick they land on ground
     */
    internal class BunnyHop : BaseModule
    {
        internal override string Name => "BunnyHop";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private readonly BaseConfig<BunnyHopSaveData> config;
        private readonly BunnyHopData[] playerData;

        internal BunnyHop() : base()
        {
            config = new BaseConfig<BunnyHopSaveData>("BunnyHop");
            playerData = new BunnyHopData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_bhop_enable", "Deactivates/Activates BunnyHop detections", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_bhop_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_bhop_detections", "Maximum detections before action", OnDetectionsCommand);
            CommandHandler.RegisterCommand("tbac_bhop_threshold", "Perfect bhops threshold", OnThresholdCommand);

            Globals.Log($"[TBAC] BunnyHop Initialized");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new BunnyHopData()
            {
                perfectBhops = 0,
                totalJumps = 0,
                lastGroundTick = 0,
                lastJumpTick = 0,
                detections = 0,
                jumpTickHistory = new List<int>()
            };
        }

        internal override void OnPlayerTick(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var data = playerData[player.Index];
            int serverTickCount = Server.TickCount;

            // Проверяем, на земле ли игрок
            bool onGround = player.Pawn.MoveType == MoveType_t.MOVETYPE_WALK && 
                           (player.Pawn.Flags & 1) != 0; // FL_ONGROUND = 1

            // Проверяем, нажата ли кнопка прыжка
            bool jumpPressed = (player.Controller.Buttons & PlayerButtons.Jump) != 0;

            if (onGround)
            {
                data.lastGroundTick = serverTickCount;
            }

            // Детектируем прыжок
            if (jumpPressed && data.lastJumpTick != serverTickCount)
            {
                data.lastJumpTick = serverTickCount;
                data.totalJumps++;

                // Проверяем, был ли прыжок сделан сразу после приземления (tick-perfect)
                int ticksSinceGround = serverTickCount - data.lastGroundTick;

                // Если прыжок произошёл в течение 1-2 тиков после приземления — это подозрительно
                if (ticksSinceGround >= 0 && ticksSinceGround <= 2)
                {
                    data.perfectBhops++;
                    data.jumpTickHistory.Add(serverTickCount);

                    // Очищаем старые записи
                    if (data.jumpTickHistory.Count > 128)
                    {
                        data.jumpTickHistory.RemoveAt(0);
                    }

                    // Проверяем на читерство
                    if (data.perfectBhops >= config.Config.PerfectBhopThreshold)
                    {
                        data.detections++;
                        int totalTicks = data.jumpTickHistory.Count > 1 
                            ? data.jumpTickHistory[^1] - data.jumpTickHistory[0] 
                            : 1;
                        float bhopRate = (float)data.perfectBhops / data.totalJumps * 100;

                        Globals.Log($"[TBAC] {player.PlayerName}: Possible BunnyHop -> Perfect: {data.perfectBhops}, Rate: {bhopRate:F1}% ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                        if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                        {
                            string reason = $"BunnyHop -> {data.perfectBhops} perfect bhops, {bhopRate:F1}% success rate";
                            OnPlayerDetected(player, reason);
                            data.detections = 0;
                            data.perfectBhops = 0;
                        }
                    }
                }
                else
                {
                    // Сбрасываем счётчик если прыжок не идеален
                    data.perfectBhops = 0;
                }
            }
        }

        internal override void OnPlayerJump(PlayerData player)
        {
            // Дополнительная проверка через событие прыжка
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var data = playerData[player.Index];
            int serverTickCount = Server.TickCount;
            int ticksSinceGround = serverTickCount - data.lastGroundTick;

            // Логирование для отладки
            // Globals.Log($"[TBAC] {player.PlayerName} jumped, ticks since ground: {ticksSinceGround}");
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                var data = playerData[player.Index];
                data.perfectBhops = 0;
                data.totalJumps = 0;
                data.detections = 0;
                data.jumpTickHistory.Clear();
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
        private void OnThresholdCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!int.TryParse(command.ArgByIndex(1), out int threshold)) return;

            if (threshold < 1 || threshold > 20)
            {
                Globals.Log($"[TBAC] Threshold must be between 1 and 20");
                return;
            }

            config.Config.PerfectBhopThreshold = threshold;
            config.Save();
        }
    }
}
