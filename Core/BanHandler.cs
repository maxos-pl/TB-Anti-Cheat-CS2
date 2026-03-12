using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.ValveConstants.Protobuf;

namespace TBAntiCheat.Core
{
    internal static class BanHandler
    {
        private static IBanStorage? _storage;
        private static string? _demoDirectory;

        internal static void Initialize()
        {
            var moduleDir = Globals.GetModuleDirectory();
            var dbPath = Path.Combine(moduleDir, "Data", "bans.db");
            _demoDirectory = Path.Combine(moduleDir, "Demos");

            // Создаём директорию для БД и демо
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            Directory.CreateDirectory(_demoDirectory);

            _storage = new SQLiteBanStorage(dbPath);

            // Инициализируем хранилище асинхронно
            _ = InitializeStorageAsync();

            Globals.Log($"[TBAC] BanHandler инициализирован (SQLite)");
        }

        private static async Task InitializeStorageAsync()
        {
            if (_storage != null)
            {
                await _storage.InitializeAsync();
            }
        }

        internal static async Task<bool> BanPlayerAsync(PlayerData player, string reason, string? detectedModules = null)
        {
            if (_storage == null)
            {
                Globals.Log("[TBAC] BanHandler не инициализирован");
                return false;
            }

            SteamID? steamID = player.Controller.AuthorizedSteamID;
            if (steamID == null)
            {
                Globals.Log("[TBAC] Невозможно забанить игрока — SteamID отсутствует");
                return false;
            }

            // Проверяем, не забанен ли уже
            if (await _storage.IsPlayerBannedAsync(steamID))
            {
                Globals.Log($"[TBAC] Игрок {player.PlayerName} уже забанен");
                return false;
            }

            var metadata = new BanMetadata
            {
                SteamID = steamID,
                Reason = reason,
                LastKnownUsername = player.PlayerName,
                MapName = Server.MapName,
                RoundsPlayed = GetPlayerRoundsPlayed(player),
                EvidenceDemoPath = GetDemoPath(player),
                DetectedModules = detectedModules ?? string.Empty
            };

            var result = await _storage.BanPlayerAsync(metadata);
            
            if (result)
            {
                Globals.Log($"[TBAC] Игрок {player.PlayerName} ({steamID.SteamId64}) забанен. Причина: {reason}");
            }

            return result;
        }

        internal static void BanPlayer(PlayerData player, string reason, string? detectedModules = null)
        {
            // Синхронная обёртка для обратной совместимости
            _ = BanPlayerAsync(player, reason, detectedModules);
        }

        internal static async Task<bool> IsPlayerBannedAsync(PlayerData player)
        {
            if (_storage == null) return false;

            SteamID? steamID = player.Controller.AuthorizedSteamID;
            return steamID != null && await _storage.IsPlayerBannedAsync(steamID);
        }

        internal static async Task<bool> IsPlayerBannedAsync(SteamID steamID)
        {
            if (_storage == null) return false;
            return await _storage.IsPlayerBannedAsync(steamID);
        }

        // Синхронная версия для обратной совместимости
        internal static bool IsPlayerBanned(PlayerData player)
        {
            return IsPlayerBannedAsync(player).Result;
        }

        internal static bool IsPlayerBanned(SteamID steamID)
        {
            return IsPlayerBannedAsync(steamID).Result;
        }

        internal static async Task<string?> GetBanReasonAsync(PlayerData player)
        {
            if (_storage == null) return string.Empty;

            SteamID? steamID = player.Controller.AuthorizedSteamID;
            return steamID == null ? string.Empty : await _storage.GetBanReasonAsync(steamID);
        }

        internal static async Task<string?> GetBanReasonAsync(SteamID steamID)
        {
            if (_storage == null) return string.Empty;
            return await _storage.GetBanReasonAsync(steamID);
        }

        // Синхронная версия
        internal static string GetBanReason(PlayerData player)
        {
            return GetBanReasonAsync(player).Result ?? string.Empty;
        }

        internal static string GetBanReason(SteamID steamID)
        {
            return GetBanReasonAsync(steamID).Result ?? string.Empty;
        }

        internal static async Task<IEnumerable<BanMetadata>> GetBanHistoryAsync(SteamID steamID)
        {
            if (_storage == null) return Enumerable.Empty<BanMetadata>();
            return await _storage.GetBanHistoryAsync(steamID);
        }

        internal static async Task<IEnumerable<BanMetadata>> GetAllBansAsync()
        {
            if (_storage == null) return Enumerable.Empty<BanMetadata>();
            return await _storage.GetAllBansAsync();
        }

        internal static async Task<bool> UnbanPlayerAsync(SteamID steamID)
        {
            if (_storage == null) return false;
            
            var result = await _storage.UnbanPlayerAsync(steamID);
            if (result)
            {
                Globals.Log($"[TBAC] Игрок {steamID.SteamId64} разбанен");
            }
            return result;
        }

        internal static async Task<int> GetTotalBansCountAsync()
        {
            if (_storage == null) return 0;
            return await _storage.GetTotalBansCountAsync();
        }

        internal static string? GetDemoPath(PlayerData player)
        {
            if (_demoDirectory == null) return null;

            SteamID? steamID = player.Controller.AuthorizedSteamID;
            if (steamID == null) return null;

            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var demoName = $"tbac_{steamID.SteamId64}_{timestamp}.dem";
            return Path.Combine(_demoDirectory, demoName);
        }

        private static int GetPlayerRoundsPlayed(PlayerData player)
        {
            // Получаем количество раундов из статистики игрока
            // В будущем можно интегрировать с системой статистики
            return 0; // Пока возвращаем 0
        }
    }
}
