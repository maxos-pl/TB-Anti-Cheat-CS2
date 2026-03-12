using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using System.Numerics;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class SpinbotSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Kick;
        public bool AlertDiscord { get; set; } = false;
        public int MaxDetectionsBeforeAction { get; set; } = 2;
        public float MinSpinSpeed { get; set; } = 180f; // градусов за тик
    }

    internal class SpinbotData
    {
        internal float lastYaw;
        internal int detections;
        internal int spinCount;
        internal List<float> yawHistory = new();
    }

    /*
     * Module: Spinbot
     * Purpose: Detect players who rotate their view at impossible speeds (spinbot)
     */
    internal class Spinbot : BaseModule
    {
        internal override string Name => "Spinbot";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private readonly BaseConfig<SpinbotSaveData> config;
        private readonly SpinbotData[] playerData;

        internal Spinbot() : base()
        {
            config = new BaseConfig<SpinbotSaveData>("Spinbot");
            playerData = new SpinbotData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_spinbot_enable", "Activates/Deactivates Spinbot detection", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_spinbot_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_spinbot_detections", "Max detections before action", OnDetectionsCommand);
            CommandHandler.RegisterCommand("tbac_spinbot_speed", "Minimum spin speed to detect", OnSpeedCommand);

            Globals.Log($"[TBAC] Spinbot Initialized");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new SpinbotData()
            {
                lastYaw = 0,
                detections = 0,
                spinCount = 0,
                yawHistory = new List<float>()
            };
        }

        internal override void OnPlayerTick(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var data = playerData[player.Index];
            QAngle eyeAngles = player.Pawn.EyeAngles;
            float currentYaw = NormalizeAngle(eyeAngles.Y);

            // Вычисляем разницу углов
            float yawDiff = Math.Abs(NormalizeAngle(currentYaw - data.lastYaw));

            // Проверяем на спин
            if (yawDiff > config.Config.MinSpinSpeed)
            {
                data.detections++;
                data.spinCount++;

                Globals.Log($"[TBAC] {player.PlayerName}: Possible Spinbot -> Yaw diff: {yawDiff:F2}° ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                {
                    string reason = $"Spinbot -> Rotation speed: {yawDiff:F2}° per tick (threshold: {config.Config.MinSpinSpeed}°)";
                    OnPlayerDetected(player, reason);
                    data.detections = 0;
                }
            }

            // Сохраняем историю для анализа паттернов
            data.yawHistory.Add(currentYaw);
            if (data.yawHistory.Count > 128) // 2 секунды истории
            {
                data.yawHistory.RemoveAt(0);
            }

            data.lastYaw = currentYaw;
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                var data = playerData[player.Index];
                data.detections = 0;
                data.spinCount = 0;
                data.yawHistory.Clear();
            }
        }

        // ----- Helper Methods -----

        private float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }

        private float CalculateYawDelta(float a, float b)
        {
            float delta = Math.Abs(a - b);
            if (delta > 180f)
            {
                delta = 360f - delta;
            }
            return delta;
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
        private void OnSpeedCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!float.TryParse(command.ArgByIndex(1), out float speed)) return;

            config.Config.MinSpinSpeed = speed;
            config.Save();
        }
    }
}
