using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.Modules.Utils;
using System.Numerics;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class AimbotSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Kick;
        public bool AlertDiscord { get; set; } = false;

        public float MaxAimbotAngle { get; set; } = 30f;
        public int MaxDetectionsBeforeAction { get; set; } = 2;
        public int SmoothingWindow { get; set; } = 3; // Для скользящего среднего
        public bool EnableSmoothCheck { get; set; } = true; // Проверка на идеальное движение
    }

    internal class PlayerAimbotData
    {
        internal required Vector3[] eyeAngleHistory;
        internal required int historyIndex;
        internal required float[] angleDiffs;
        internal required int diffIndex;

        internal int detections;
        internal int smoothDetections;
        internal float totalAngleChange;
        internal int angleSamples;

        internal void Reset()
        {
            historyIndex = 0;
            diffIndex = 0;
            detections = 0;
            smoothDetections = 0;
            totalAngleChange = 0;
            angleSamples = 0;
        }
    }

    /*
     * Module: Aimbot
     * Purpose: Detect players which flick with their eye angles at high velocity
     * Improvements: Continuous tick-by-tick checking, moving average, smooth detection
     */
    internal class Aimbot : BaseModule
    {
        internal override string Name => "Aimbot";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private const int aimbotMaxHistory = 128; // 2 секунды истории при 64 tickrate
        private const int angleDiffHistory = 64;  // 1 секунда истории углов

        private readonly BaseConfig<AimbotSaveData> config;
        private readonly PlayerAimbotData[] playerData;

        internal Aimbot() : base()
        {
            config = new BaseConfig<AimbotSaveData>("Aimbot");
            playerData = new PlayerAimbotData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_aimbot_enable", "Activates/Deactivates the aimbot detection", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_aimbot_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_aimbot_angle", "Max angle in a single tick before detection", OnAngleCommand);
            CommandHandler.RegisterCommand("tbac_aimbot_detections", "Maximum detections before an action", OnDetectionsCommand);
            CommandHandler.RegisterCommand("tbac_aimbot_smooth", "Enable smooth movement check", OnSmoothCommand);

            Globals.Log($"[TBAC] Aimbot Initialized (Enhanced)");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new PlayerAimbotData()
            {
                eyeAngleHistory = new Vector3[aimbotMaxHistory],
                historyIndex = 0,
                angleDiffs = new float[angleDiffHistory],
                diffIndex = 0,
                detections = 0,
                smoothDetections = 0,
                totalAngleChange = 0,
                angleSamples = 0
            };
        }

        internal override void OnPlayerDead(PlayerData victim, PlayerData shooter)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (shooter.IsBot) return;

            // Проверяем детекции при смерти (оригинальная логика + новая)
            CheckAimbotOnDeath(shooter, victim);
        }

        internal override void OnPlayerTick(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            PlayerAimbotData aimbotData = playerData[player.Index];

            // Получаем текущие углы
            QAngle eyeAngles = player.Pawn.EyeAngles;
            Vector3 currentAngle = new Vector3(eyeAngles.X, eyeAngles.Y, eyeAngles.Z);

            // Сохраняем в историю
            aimbotData.eyeAngleHistory[aimbotData.historyIndex] = currentAngle;
            aimbotData.historyIndex++;
            if (aimbotData.historyIndex >= aimbotMaxHistory)
            {
                aimbotData.historyIndex = 0;
            }

            // Вычисляем разницу углов с предыдущим тиком
            int prevIndex = aimbotData.historyIndex;
            if (prevIndex >= aimbotMaxHistory) prevIndex = 0;

            Vector3 lastAngle = aimbotData.eyeAngleHistory[prevIndex];
            float angleDiff = CalculateAngleDistance(lastAngle, currentAngle);

            // Сохраняем разницу в историю для скользящего среднего
            aimbotData.angleDiffs[aimbotData.diffIndex] = angleDiff;
            aimbotData.diffIndex++;
            if (aimbotData.diffIndex >= angleDiffHistory)
            {
                aimbotData.diffIndex = 0;
            }

            // Считаем статистику
            aimbotData.totalAngleChange += angleDiff;
            aimbotData.angleSamples++;

            // Проверяем на аимбот в реальном времени
            CheckAimbotOnTick(player, aimbotData, angleDiff);
        }

        internal override void OnPlayerShoot(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var aimbotData = playerData[player.Index];

            // Проверяем угол в момент выстрела
            int prevIndex = aimbotData.historyIndex;
            if (prevIndex >= aimbotMaxHistory) prevIndex = 0;

            Vector3 lastAngle = aimbotData.eyeAngleHistory[prevIndex];
            QAngle currentEyeAngles = player.Pawn.EyeAngles;
            Vector3 currentAngle = new Vector3(currentEyeAngles.X, currentEyeAngles.Y, currentEyeAngles.Z);

            float angleDiff = CalculateAngleDistance(lastAngle, currentAngle);

            // Если выстрел произошёл сразу после большого изменения угла — подозрительно
            if (angleDiff > config.Config.MaxAimbotAngle * 0.5f)
            {
                Globals.Log($"[TBAC] {player.PlayerName}: Suspicious aimbot on shoot -> {angleDiff:F2}°");
            }
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                PlayerAimbotData aimbotData = playerData[player.Index];
                aimbotData.Reset();
            }
        }

        // ----- Detection Methods -----

        private void CheckAimbotOnTick(PlayerData player, PlayerAimbotData data, float currentAngleDiff)
        {
            float maxAngle = config.Config.MaxAimbotAngle;

            // Проверка 1: Мгновенный флик
            if (currentAngleDiff > maxAngle)
            {
                data.detections++;
                Globals.Log($"[TBAC] {player.PlayerName}: Flick detected -> {currentAngleDiff:F2}° ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                {
                    OnAimbotDetected(player, data, $"Flick: {currentAngleDiff:F2}°");
                    return;
                }
            }

            // Проверка 2: Скользящее среднее (для обнаружения плавного аимбота)
            if (config.Config.EnableSmoothCheck && data.angleSamples >= config.Config.SmoothingWindow)
            {
                float movingAvg = CalculateMovingAverage(data.angleDiffs, config.Config.SmoothingWindow);
                
                // Если среднее изменение угла стабильно высокое — подозрительно
                if (movingAvg > maxAngle * 0.3f && movingAvg < maxAngle)
                {
                    data.smoothDetections++;
                    
                    if (data.smoothDetections >= config.Config.MaxDetectionsBeforeAction * 2)
                    {
                        OnAimbotDetected(player, data, $"Smooth aim: {movingAvg:F2}° avg");
                        data.smoothDetections = 0;
                    }
                }
            }
        }

        private void CheckAimbotOnDeath(PlayerData shooter, PlayerData victim)
        {
            PlayerAimbotData aimbotData = playerData[shooter.Index];
            float maxAngle = config.Config.MaxAimbotAngle;

            // Анализируем историю углов перед убийством
            int historyIndex = aimbotData.historyIndex;
            Vector3 lastAngle = aimbotData.eyeAngleHistory[historyIndex];

            historyIndex++;
            if (historyIndex >= aimbotMaxHistory) historyIndex = 0;

            for (int i = 0; i < aimbotMaxHistory; i++)
            {
                if (historyIndex >= aimbotMaxHistory)
                {
                    historyIndex = 0;
                }

                Vector3 currentAngle = aimbotData.eyeAngleHistory[historyIndex];
                float angleDiff = CalculateAngleDistance(lastAngle, currentAngle);

                // Нормализуем угол
                if (angleDiff > 180f)
                {
                    angleDiff = Math.Abs(angleDiff - 360);
                }

                if (angleDiff > maxAngle)
                {
                    OnAimbotDetected(shooter, aimbotData, $"Post-death check: {angleDiff:F2}°");
                    break;
                }

                lastAngle = currentAngle;
                historyIndex++;
            }
        }

        private void OnAimbotDetected(PlayerData player, PlayerAimbotData data, string details)
        {
            string reason = $"Aimbot -> {details}";
            OnPlayerDetected(player, reason);
            
            // Частичный сброс
            data.detections = 0;
        }

        // ----- Helper Functions -----

        public static float CalculateAngleDistance(Vector3 a, Vector3 b)
        {
            float deltaX = Math.Abs(a.X - b.X);
            float deltaY = Math.Abs(a.Y - b.Y);
            float deltaZ = Math.Abs(a.Z - b.Z);

            // Используем только X и Y для детекции (pitch и yaw)
            return MathF.Sqrt(deltaX * deltaX + deltaY * deltaY);
        }

        private float CalculateMovingAverage(float[] values, int windowSize)
        {
            if (values.Length < windowSize) return 0f;

            float sum = 0;
            int count = 0;
            int startIndex = values.Length - windowSize;

            for (int i = startIndex; i < values.Length; i++)
            {
                sum += values[i];
                count++;
            }

            return count > 0 ? sum / count : 0f;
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
        private void OnAngleCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!float.TryParse(command.ArgByIndex(1), out float angle)) return;

            if (angle < 1f || angle > 180f)
            {
                Globals.Log($"[TBAC] Angle must be between 1 and 180");
                return;
            }

            config.Config.MaxAimbotAngle = angle;
            config.Save();
        }

        [RequiresPermissions("@css/admin")]
        private void OnDetectionsCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!int.TryParse(command.ArgByIndex(1), out int detections)) return;

            if (detections < 1 || detections > 20)
            {
                Globals.Log($"[TBAC] Detections must be between 1 and 20");
                return;
            }

            config.Config.MaxDetectionsBeforeAction = detections;
            config.Save();
        }

        [RequiresPermissions("@css/admin")]
        private void OnSmoothCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!bool.TryParse(command.ArgByIndex(1), out bool enable)) return;

            config.Config.EnableSmoothCheck = enable;
            config.Save();
        }
    }
}
