using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using TBAntiCheat.Core;

namespace TBAntiCheat.Detections
{
    internal static class BaseCaller
    {
        // Кэшированный массив для избежания аллокаций
        private static readonly BaseModule[] _modulesCache = [];

        internal static void OnPlayerJoin(PlayerData player)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerJoin(player);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerLeave(PlayerData player)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerLeave(player);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerJump(PlayerData player)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerJump(player);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerHurt(PlayerData victim, PlayerData shooter, HitGroup_t hitgroup)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerHurt(victim, shooter, hitgroup);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerDead(PlayerData victim, PlayerData shooter)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerDead(victim, shooter);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerShoot(PlayerData player)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerShoot(player);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnPlayerTick(PlayerData player)
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnPlayerTick(player);
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnRoundStart()
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnRoundStart();
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnRoundEnd()
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnRoundEnd();
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }

        internal static void OnGameTick()
        {
            var modules = Globals.Modules;
            for (int i = 0; i < modules.Length; i++)
            {
                try
                {
                    modules[i].OnGameTick();
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Исключение в {modules[i].Name} -> {e.Message} | {e.StackTrace}");
                }
            }
        }
    }
}
