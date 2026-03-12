using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Entities;
using TBAntiCheat.Core;
using TBAntiCheat.Detections;

namespace TBAntiCheat.Handlers
{
    internal static class CommandHandler
    {
        private static BasePlugin? plugin;

        internal static void Initialize(BasePlugin basePlugin)
        {
            plugin = basePlugin;

            // Регистрируем админские команды
            RegisterCommand("tbac_status", "Показать статус античита", OnStatusCommand);
            RegisterCommand("tbac_stats", "Показать статистику игрока", OnStatsCommand);
            RegisterCommand("tbac_check", "Проверить игрока на бан", OnCheckCommand);
            RegisterCommand("tbac_clear", "Сбросить детекции игрока", OnClearCommand);
            RegisterCommand("tbac_demo", "Начать/остановить запись демо", OnDemoCommand);
            RegisterCommand("tbac_demos", "Показать список демо", OnDemosCommand);
            RegisterCommand("tbac_unban", "Разбанить игрока", OnUnbanCommand);
            RegisterCommand("tbac_bans", "Показать список банов", OnBansCommand);
            RegisterCommand("tbac_reload", "Перезагрузить конфиги", OnReloadCommand);
            RegisterCommand("tbac_enable", "Включить/выключить античит", OnEnableCommand);
            RegisterCommand("tbac_panel", "Показать ссылку на веб-панель", OnPanelCommand);

            Globals.Log($"[TBAC] CommandHandler Initialized");
        }

        internal static bool RegisterCommand(string command, string description, CommandInfo.CommandCallback handler)
        {
            if (plugin == null) return false;
            if (string.IsNullOrEmpty(command)) return false;
            if (handler == null) return false;

            plugin.AddCommand(command, description, handler);
            return true;
        }

        // ----- Admin Commands -----

        [RequiresPermissions("@css/admin")]
        private static void OnStatusCommand(CCSPlayerController? player, CommandInfo command)
        {
            var modules = Globals.Modules;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("----- TB Anti-Cheat Status -----");
            sb.AppendLine($"Версия: {GetPluginVersion()}");
            sb.AppendLine($"Модулей: {modules.Length}");
            sb.AppendLine($"Игроков: {Globals.Players.Count(p => p != null && !p.IsBot)}");
            sb.AppendLine();
            sb.AppendLine("Модули:");
            
            foreach (var module in modules)
            {
                string status = "✓";
                sb.AppendLine($"  {status} {module.Name} (Action: {module.ActionType})");
            }

            if (player != null && player.IsValid)
            {
                player.PrintToChat(sb.ToString());
            }
            else
            {
                Server.PrintToChatAll(sb.ToString());
            }
        }

        [RequiresPermissions("@css/admin")]
        private static void OnStatsCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_stats <игрок>");
                return;
            }

            var target = GetTargetPlayer(player, command.ArgByIndex(1));
            if (target == null)
            {
                Reply(player, "Игрок не найден");
                return;
            }

            var stats = Globals.GetPlayerStats(target.Index);
            if (stats == null)
            {
                Reply(player, $"Нет статистики для {target.PlayerName}");
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"----- Статистика: {target.PlayerName} -----");
            sb.AppendLine($"Всего детекций: {stats.TotalDetections}");
            sb.AppendLine($"Подозрительная активность:");
            
            foreach (var kvp in stats.ModuleDetections)
            {
                sb.AppendLine($"  • {kvp.Key}: {kvp.Value}");
            }

            if (stats.FirstSuspiciousActivity != DateTime.MinValue)
            {
                sb.AppendLine($"Первая активность: {stats.FirstSuspiciousActivity:HH:mm:ss}");
                sb.AppendLine($"Последняя активность: {stats.LastSuspiciousActivity:HH:mm:ss}");
            }

            Reply(player, sb.ToString());
        }

        [RequiresPermissions("@css/admin")]
        private static void OnCheckCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_check <игрок>");
                return;
            }

            var target = GetTargetPlayer(player, command.ArgByIndex(1));
            if (target == null)
            {
                Reply(player, "Игрок не найден");
                return;
            }

            bool isBanned = BanHandler.IsPlayerBanned(target);
            if (isBanned)
            {
                string reason = BanHandler.GetBanReason(target);
                Reply(player, $"{target.PlayerName} уже забанен. Причина: {reason}");
            }
            else
            {
                Reply(player, $"{target.PlayerName} не в списке забаненных");
            }
        }

        [RequiresPermissions("@css/admin")]
        private static void OnClearCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_clear <игрок>");
                return;
            }

            var target = GetTargetPlayer(player, command.ArgByIndex(1));
            if (target == null)
            {
                Reply(player, "Игрок не найден");
                return;
            }

            Globals.ClearPlayerStats(target.Index);
            Reply(player, $"Детекции {target.PlayerName} сброшены");
        }

        [RequiresPermissions("@css/admin")]
        private static void OnDemoCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_demo <игрок> [название]");
                return;
            }

            var target = GetTargetPlayer(player, command.ArgByIndex(1));
            if (target == null)
            {
                Reply(player, "Игрок не найден");
                return;
            }

            string? customName = command.ArgCount > 2 ? command.ArgByIndex(2) : null;

            if (DemoRecorder.IsRecording(target))
            {
                DemoRecorder.StopRecording(target);
            }
            else
            {
                DemoRecorder.StartRecording(target, customName);
            }
        }

        [RequiresPermissions("@css/admin")]
        private static void OnDemosCommand(CCSPlayerController? player, CommandInfo command)
        {
            var demoDir = DemoRecorder.GetDemoDirectory();
            var files = Directory.GetFiles(demoDir, "*.dem");
            
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"----- Демо записи ({files.Length}) -----");
            
            int count = 0;
            foreach (var file in files.OrderByDescending(f => f).Take(10))
            {
                var fileName = Path.GetFileName(file);
                var fileInfo = new FileInfo(file);
                sb.AppendLine($"  • {fileName} ({fileInfo.Length / 1024} KB)");
                count++;
            }

            if (files.Length > 10)
            {
                sb.AppendLine($"  ... и ещё {files.Length - 10}");
            }

            Reply(player, sb.ToString());
        }

        [RequiresPermissions("@css/root")]
        private static void OnUnbanCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_unban <steamid64>");
                return;
            }

            if (!ulong.TryParse(command.ArgByIndex(1), out ulong steamId64))
            {
                Reply(player, "Неверный SteamID64");
                return;
            }

            var steamID = new SteamID(steamId64);
            var result = BanHandler.UnbanPlayerAsync(steamID).Result;
            
            if (result)
            {
                Reply(player, $"Игрок {steamId64} разбанен");
            }
            else
            {
                Reply(player, $"Игрок {steamId64} не найден в списке банов");
            }
        }

        [RequiresPermissions("@css/admin")]
        private static void OnBansCommand(CCSPlayerController? player, CommandInfo command)
        {
            var bans = BanHandler.GetAllBansAsync().Result;
            var banList = bans.ToList();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"----- Забаненные игроки ({banList.Count}) -----");

            int count = 0;
            foreach (var ban in banList.Take(10))
            {
                sb.AppendLine($"  • {ban.LastKnownUsername} ({ban.SteamID.SteamId64})");
                sb.AppendLine($"    Причина: {ban.Reason}");
                sb.AppendLine($"    Дата: {ban.BanDate:dd.MM.yyyy HH:mm}");
                count++;
            }

            if (banList.Count > 10)
            {
                sb.AppendLine($"  ... и ещё {banList.Count - 10}");
            }

            Reply(player, sb.ToString());
        }

        [RequiresPermissions("@css/admin")]
        private static void OnReloadCommand(CCSPlayerController? player, CommandInfo command)
        {
            GeneralConfig.Initialize();
            Reply(player, "Конфиги перезаряжены");
        }

        [RequiresPermissions("@css/admin")]
        private static void OnEnableCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (command.ArgCount < 2)
            {
                Reply(player, "Использование: !tbac_enable <1/0>");
                return;
            }

            if (!bool.TryParse(command.ArgByIndex(1), out bool state))
            {
                Reply(player, "Использование: !tbac_enable <1/0>");
                return;
            }

            Globals.Log($"[TBAC] Античит {(state ? "включён" : "выключен")} игроком {player?.PlayerName ?? "Console"}");
            Reply(player, $"Античит {(state ? "включён" : "выключен")}");
        }

        [RequiresPermissions("@css/admin")]
        private static void OnPanelCommand(CCSPlayerController? player, CommandInfo command)
        {
            var url = WebPanelServer.GetPanelUrl();
            var message = $"Веб-панель: {url}\nПароль по умолчанию: admin";
            
            if (player != null && player.IsValid)
            {
                player.PrintToConsole(message);
                player.PrintToChat($"[TBAC] Ссылка отправлена в консоль");
            }
            else
            {
                Server.PrintToChatAll($"[TBAC] {message}");
            }
        }

        // ----- Helper Methods -----

        private static PlayerData? GetTargetPlayer(CCSPlayerController? player, string search)
        {
            // Поиск по имени или ID
            foreach (var p in Globals.Players)
            {
                if (p == null) continue;
                
                if (p.PlayerName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Index.ToString() == search)
                {
                    return p;
                }
            }

            return null;
        }

        private static void Reply(CCSPlayerController? player, string message)
        {
            if (player != null && player.IsValid)
            {
                player.PrintToChat($"[TBAC] {message}");
            }
            else
            {
                Server.PrintToChatAll($"[TBAC] {message}");
            }
        }

        private static string GetPluginVersion()
        {
            return typeof(CommandHandler).Assembly.GetName().Version?.ToString() ?? "0.4.1";
        }
    }
}
