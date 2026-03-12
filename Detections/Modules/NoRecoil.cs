using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Detections.Modules
{
    public class NoRecoilSaveData
    {
        public bool DetectionEnabled { get; set; } = true;
        public ActionType DetectionAction { get; set; } = ActionType.Kick;
        public bool AlertDiscord { get; set; } = false;
        public int MaxDetectionsBeforeAction { get; set; } = 5;
        public float RecoilTolerance { get; set; } = 0.15f; // Допустимое отклонение (15%)
    }

    internal class NoRecoilData
    {
        internal QAngle lastPunchAngle = new QAngle(0, 0, 0);
        internal int shotsFired;
        internal int noRecoilShots;
        internal int detections;
        internal List<(int tick, QAngle punch, QAngle eye)> recoilHistory = new();
    }

    /*
     * Module: NoRecoil
     * Purpose: Detect players who have no recoil pattern (punch angle not matching eye angles)
     */
    internal class NoRecoil : BaseModule
    {
        internal override string Name => "NoRecoil";
        internal override ActionType ActionType => config.Config.DetectionAction;
        internal override bool AlertDiscord => config.Config.AlertDiscord;

        private readonly BaseConfig<NoRecoilSaveData> config;
        private readonly NoRecoilData[] playerData;

        internal NoRecoil() : base()
        {
            config = new BaseConfig<NoRecoilSaveData>("NoRecoil");
            playerData = new NoRecoilData[Server.MaxPlayers];

            CommandHandler.RegisterCommand("tbac_norecoil_enable", "Activates/Deactivates NoRecoil detection", OnEnableCommand);
            CommandHandler.RegisterCommand("tbac_norecoil_action", "Which action to take. 0=none | 1=log | 2=kick | 3=ban", OnActionCommand);
            CommandHandler.RegisterCommand("tbac_norecoil_detections", "Max detections before action", OnDetectionsCommand);
            CommandHandler.RegisterCommand("tbac_norecoil_tolerance", "Recoil tolerance (0.0-1.0)", OnToleranceCommand);

            Globals.Log($"[TBAC] NoRecoil Initialized");
        }

        internal override void OnPlayerJoin(PlayerData player)
        {
            if (player.IsBot) return;

            playerData[player.Index] = new NoRecoilData()
            {
                lastPunchAngle = new QAngle(0, 0, 0),
                shotsFired = 0,
                noRecoilShots = 0,
                detections = 0,
                recoilHistory = new List<(int, QAngle, QAngle)>()
            };
        }

        internal override void OnPlayerShoot(PlayerData player)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (player.IsBot) return;

            var data = playerData[player.Index];
            var weapon = player.GetWeapon();

            if (weapon == null) return;

            // Проверяем оружие — некоторые не имеют отдачи
            string weaponName = weapon.DesignerName;
            if (weaponName == "weapon_knife" || weaponName == "weapon_c4" || 
                weaponName == "weapon_healthshot" || weaponName.Contains("grenade"))
            {
                return;
            }

            data.shotsFired++;

            // Получаем текущий punch angle (отдача)
            var currentPunchAngle = player.Pawn.AimPunchAngle;
            var eyeAngles = player.Pawn.EyeAngles;

            // Сохраняем в историю
            data.recoilHistory.Add((Server.TickCount, new QAngle(currentPunchAngle.X, currentPunchAngle.Y, currentPunchAngle.Z), 
                                                     new QAngle(eyeAngles.X, eyeAngles.Y, eyeAngles.Z)));

            if (data.recoilHistory.Count > 32)
            {
                data.recoilHistory.RemoveAt(0);
            }

            // Проверяем, есть ли отдача
            if (data.shotsFired > 3) // Даём несколько выстрелов на разгон
            {
                bool hasRecoil = Math.Abs(currentPunchAngle.X) > 5f || Math.Abs(currentPunchAngle.Y) > 5f;
                bool isShooting = data.shotsFired > 0;

                // Если игрок стреляет, но отдачи нет — подозрительно
                if (isShooting && !hasRecoil)
                {
                    data.noRecoilShots++;

                    // Проверяем паттерн — если после многих выстрелов отдачи всё ещё нет
                    if (data.noRecoilShots >= 5)
                    {
                        data.detections++;
                        Globals.Log($"[TBAC] {player.PlayerName}: Possible NoRecoil -> Shots: {data.shotsFired}, NoRecoilShots: {data.noRecoilShots} ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                        if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                        {
                            string reason = $"NoRecoil -> {data.noRecoilShots} shots without recoil pattern";
                            OnPlayerDetected(player, reason);
                            data.detections = 0;
                            data.noRecoilShots = 0;
                        }
                    }
                }
                else
                {
                    // Сбрасываем счётчик если отдача обнаружена
                    data.noRecoilShots = 0;
                }
            }

            data.lastPunchAngle = new QAngle(currentPunchAngle.X, currentPunchAngle.Y, currentPunchAngle.Z);
        }

        internal override void OnPlayerDead(PlayerData victim, PlayerData shooter)
        {
            if (config.Config.DetectionEnabled == false) return;
            if (shooter.IsBot) return;

            var data = playerData[shooter.Index];
            
            // Анализируем историю отдачи
            if (data.recoilHistory.Count >= 10)
            {
                float totalPunchChange = 0;
                for (int i = 1; i < data.recoilHistory.Count; i++)
                {
                    var prev = data.recoilHistory[i - 1].punch;
                    var curr = data.recoilHistory[i].punch;
                    totalPunchChange += Math.Abs(curr.X - prev.X) + Math.Abs(curr.Y - prev.Y);
                }

                float avgPunchChange = totalPunchChange / data.recoilHistory.Count;

                // Если изменение punch angle слишком маленькое — это подозрительно
                if (avgPunchChange < 0.5f)
                {
                    data.detections++;
                    Globals.Log($"[TBAC] {shooter.PlayerName}: Possible NoRecoil (Pattern Analysis) -> Avg Punch Change: {avgPunchChange:F2} ({data.detections}/{config.Config.MaxDetectionsBeforeAction})");

                    if (data.detections >= config.Config.MaxDetectionsBeforeAction)
                    {
                        string reason = $"NoRecoil -> Average punch change: {avgPunchChange:F2} (too low)";
                        OnPlayerDetected(shooter, reason);
                        data.detections = 0;
                    }
                }
            }
        }

        internal override void OnRoundStart()
        {
            foreach (var player in Globals.Players)
            {
                if (player == null || player.IsBot) continue;

                var data = playerData[player.Index];
                data.shotsFired = 0;
                data.noRecoilShots = 0;
                data.detections = 0;
                data.recoilHistory.Clear();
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
        private void OnToleranceCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount != 2) return;
            if (!float.TryParse(command.ArgByIndex(1), out float tolerance)) return;

            if (tolerance < 0f || tolerance > 1f)
            {
                Globals.Log($"[TBAC] Tolerance must be between 0.0 and 1.0");
                return;
            }

            config.Config.RecoilTolerance = tolerance;
            config.Save();
        }
    }
}
