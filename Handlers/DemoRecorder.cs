using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Entities;
using TBAntiCheat.Core;
using TBAntiCheat.Handlers;

namespace TBAntiCheat.Handlers
{
    internal class DemoRecording
    {
        public string FileName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public PlayerData Player { get; set; } = null!;
        public bool IsActive { get; set; }
    }

    internal static class DemoRecorder
    {
        private static readonly Dictionary<int, DemoRecording> _activeRecordings = new();
        private static string _demoDirectory = string.Empty;

        internal static void Initialize()
        {
            _demoDirectory = Path.Combine(Globals.GetModuleDirectory(), "Demos");
            Directory.CreateDirectory(_demoDirectory);
            
            Globals.Log($"[TBAC] DemoRecorder инициализирован. Путь: {_demoDirectory}");
        }

        internal static bool StartRecording(PlayerData player, string? customName = null)
        {
            if (_activeRecordings.ContainsKey(player.Index))
            {
                Globals.Log($"[TBAC] Запись уже активна для {player.PlayerName}");
                return false;
            }

            SteamID? steamID = player.Controller.AuthorizedSteamID;
            if (steamID == null)
            {
                Globals.Log($"[TBAC] Невозможно начать запись — SteamID отсутствует");
                return false;
            }

            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            string fileName = customName ?? $"tbac_{steamID.SteamId64}_{timestamp}";
            string demoName = $"{fileName}.dem";
            string fullPath = Path.Combine(_demoDirectory, demoName);

            // Начинаем запись
            Server.ExecuteCommand($"tv_record {fullPath}");

            var recording = new DemoRecording
            {
                FileName = demoName,
                StartTime = DateTime.Now,
                Player = player,
                IsActive = true
            };

            _activeRecordings[player.Index] = recording;

            Globals.Log($"[TBAC] Начата запись демо для {player.PlayerName} -> {demoName}");
            
            // Отправляем сообщение в чат
            player.Controller.PrintToChat($"[TBAC] Запись демо началась: {demoName}");

            return true;
        }

        internal static bool StopRecording(PlayerData player)
        {
            if (!_activeRecordings.TryGetValue(player.Index, out var recording))
            {
                return false;
            }

            // Останавливаем запись
            Server.ExecuteCommand("tv_stoprecord");

            _activeRecordings.Remove(player.Index);

            TimeSpan duration = DateTime.Now - recording.StartTime;
            Globals.Log($"[TBAC] Запись демо остановлена. Файл: {recording.FileName}, Длительность: {duration}");

            player.Controller.PrintToChat($"[TBAC] Запись демо остановлена: {recording.FileName}");

            return true;
        }

        internal static bool IsRecording(PlayerData player)
        {
            return _activeRecordings.ContainsKey(player.Index);
        }

        internal static DemoRecording? GetRecording(PlayerData player)
        {
            _activeRecordings.TryGetValue(player.Index, out var recording);
            return recording;
        }

        internal static IEnumerable<DemoRecording> GetAllActiveRecordings()
        {
            return _activeRecordings.Values;
        }

        internal static void StopAllRecordings()
        {
            Server.ExecuteCommand("tv_stoprecord");
            
            foreach (var recording in _activeRecordings.Values)
            {
                Globals.Log($"[TBAC] Остановлена запись: {recording.FileName}");
            }

            _activeRecordings.Clear();
        }

        internal static string GetDemoDirectory()
        {
            return _demoDirectory;
        }

        internal static IEnumerable<string> GetDemosForPlayer(SteamID steamID)
        {
            var pattern = $"tbac_{steamID.SteamId64}_*.dem";
            return Directory.GetFiles(_demoDirectory, pattern)
                           .Select(Path.GetFileName)
                           .Where(f => f != null)
                           .Select(f => f!)
                           .OrderByDescending(f => f);
        }
    }
}
