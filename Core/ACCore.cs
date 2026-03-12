using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core;
using TBAntiCheat.Handlers;
using TBAntiCheat.Integration;

namespace TBAntiCheat.Core
{
    [MinimumApiVersion(318)]
    public class ACCore : BasePlugin
    {
        public override string ModuleName => "TB Anti-Cheat";
        public override string ModuleVersion => "0.6.0";
        public override string ModuleAuthor => "Killer_bigpoint";
        public override string ModuleDescription => "Anti-Cheat for CS2 (Enhanced + WebPanel)";

        public override void Load(bool hotReload)
        {
            Globals.PreInit(this, Logger);
            Globals.Log($"[TBAC] Loading (hotReload: {hotReload})");

            if (hotReload)
            {
                Globals.Initialize(hotReload);
            }

            BanHandler.Initialize();
            DemoRecorder.Initialize();
            WebPanelServer.Initialize();
            CommandHandler.Initialize(this);

            EventListeners.Initialize(this);
            EventHandlers.Initialize(this, hotReload);

            UserMessagesHandler.Initialize(this);

            GeneralConfig.Initialize();
            DiscordIntegration.InitializeWebhook();

            Globals.Log($"[TBAC] Loaded (v{ModuleVersion})");
        }

        public override void Unload(bool hotReload)
        {
            Globals.Log($"[TBAC] Unloading (hotReload: {hotReload})");
            
            // Останавливаем все записи демо
            DemoRecorder.StopAllRecordings();
            
            // Останавливаем веб-панель
            WebPanelServer.StopServer();
            
            base.Unload(hotReload);
        }
    }
}
