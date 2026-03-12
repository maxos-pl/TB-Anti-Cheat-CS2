using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.ValveConstants.Protobuf;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using TBAntiCheat.Detections;
using TBAntiCheat.Detections.Modules;

namespace TBAntiCheat.Core
{
    internal class PlayerData
    {
        internal required CCSPlayerController Controller;
        internal required CCSPlayerPawn Pawn;

        internal required int Index;
        internal required bool IsBot;

        internal string PlayerName => Controller.PlayerName;
        internal string SteamID => Controller.AuthorizedSteamID?.SteamId2 ?? "Invalid SteamID";
        internal ulong SteamId64 => Controller.AuthorizedSteamID?.SteamId64 ?? 0;

        internal CCSWeaponBaseGun GetWeapon()
        {
            CPlayer_WeaponServices? weaponServices = Pawn.WeaponServices;
            if (weaponServices == null)
            {
                return null!;
            }

            CBasePlayerWeapon? weaponBase = weaponServices.ActiveWeapon.Value;
            if (weaponBase == null)
            {
                return null!;
            }

            return new CCSWeaponBaseGun(weaponBase.Handle);
        }

        internal void Disconnect(NetworkDisconnectionReason reason)
        {
            Controller.Disconnect(reason);
        }
    }

    internal class PlayerStats
    {
        public int TotalDetections { get; set; }
        public Dictionary<string, int> ModuleDetections { get; set; } = new();
        public DateTime FirstSuspiciousActivity { get; set; } = DateTime.MinValue;
        public DateTime LastSuspiciousActivity { get; set; } = DateTime.MinValue;
        public int RoundsPlayed { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Headshots { get; set; }
        public int DamageDealt { get; set; }

        public void AddDetection(string moduleName)
        {
            TotalDetections++;
            if (!ModuleDetections.ContainsKey(moduleName))
            {
                ModuleDetections[moduleName] = 0;
            }
            ModuleDetections[moduleName]++;

            if (FirstSuspiciousActivity == DateTime.MinValue)
            {
                FirstSuspiciousActivity = DateTime.Now;
            }
            LastSuspiciousActivity = DateTime.Now;
        }

        public void Reset()
        {
            TotalDetections = 0;
            ModuleDetections.Clear();
            FirstSuspiciousActivity = DateTime.MinValue;
            LastSuspiciousActivity = DateTime.MinValue;
        }
    }

    internal static class Globals
    {
        private static bool initializedOnce = false;

        private static ACCore? pluginCore = null;
        private static ILogger? logger = null;

        // Thread-safe коллекции
        private static readonly ReaderWriterLockSlim _playersLock = new();
        private static PlayerData[] _players = [];
        
        private static readonly ConcurrentDictionary<int, PlayerStats> _playerStats = new();

        // Кэшированный массив модулей для производительности
        private static BaseModule[] _modules = [];

        internal static PlayerData[] Players
        {
            get
            {
                _playersLock.EnterReadLock();
                try
                {
                    return _players.ToArray();
                }
                finally
                {
                    _playersLock.ExitReadLock();
                }
            }
        }

        internal static BaseModule[] Modules => _modules;

        internal static void PreInit(ACCore core, ILogger log)
        {
            pluginCore = core;
            logger = log;
        }

        internal static void Initialize(bool forceReinitialize)
        {
            _playersLock.EnterWriteLock();
            try
            {
                _players = new PlayerData[Server.MaxPlayers];
            }
            finally
            {
                _playersLock.ExitWriteLock();
            }

            _playerStats.Clear();

            if (initializedOnce && !forceReinitialize)
            {
                return;
            }

            Log($"[TBAC] Globals Initializing (forced: {forceReinitialize})");

            _modules =
            [
                new Aimbot(),
                //new Backtrack(),
                new BunnyHop(),
                new RapidFire(),
                new UntrustedAngles(),
                new Triggerbot(),
                new Wallbang(),
                new Spinbot(),
                new NoRecoil()
            ];

            initializedOnce = true;

            Log($"[TBAC] Globals Initialized");
        }

        internal static PlayerData? GetPlayer(int index)
        {
            _playersLock.EnterReadLock();
            try
            {
                if (index < 0 || index >= _players.Length)
                    return null;
                return _players[index];
            }
            finally
            {
                _playersLock.ExitReadLock();
            }
        }

        internal static void SetPlayer(int index, PlayerData? player)
        {
            _playersLock.EnterWriteLock();
            try
            {
                if (index >= 0 && index < _players.Length)
                {
                    _players[index] = player!;
                }
            }
            finally
            {
                _playersLock.ExitWriteLock();
            }
        }

        internal static PlayerStats GetOrCreatePlayerStats(int index)
        {
            return _playerStats.GetOrAdd(index, _ => new PlayerStats());
        }

        internal static PlayerStats? GetPlayerStats(int index)
        {
            _playerStats.TryGetValue(index, out var stats);
            return stats;
        }

        internal static void RemovePlayerStats(int index)
        {
            _playerStats.TryRemove(index, out _);
        }

        internal static void ClearPlayerStats(int index)
        {
            if (_playerStats.TryGetValue(index, out var stats))
            {
                stats.Reset();
            }
        }

        internal static string GetModuleDirectory()
        {
            if (pluginCore == null)
            {
                return string.Empty;
            }

            return pluginCore.ModuleDirectory;
        }

        internal static void Log(string message)
        {
            logger?.Log(LogLevel.Information, message);
        }
    }
}
