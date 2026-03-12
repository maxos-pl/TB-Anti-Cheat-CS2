using System.Text.Json;
using System.Timers;

namespace TBAntiCheat.Core
{
    internal class BaseConfig
    {
        internal static readonly JsonSerializerOptions JsonSerializerOptions = new JsonSerializerOptions()
        {
            WriteIndented = true
        };
    }

    internal class BaseConfig<T> where T : new()
    {
        internal T Config { get; private set; }
        protected readonly string configPath = string.Empty;
        
        private readonly System.Timers.Timer _autoSaveTimer;
        private bool _isDirty = false;
        private readonly object _lock = new();

        internal BaseConfig(string path, int autoSaveIntervalSeconds = 30)
        {
            string folderPath = $"{Globals.GetModuleDirectory()}/Configs/";
            if (Directory.Exists(folderPath) == false)
            {
                Directory.CreateDirectory(folderPath);
            }

            configPath = $"{folderPath}{path}.json";
            Config = new T();

            // Настраиваем автосохранение
            _autoSaveTimer = new System.Timers.Timer(autoSaveIntervalSeconds * 1000);
            _autoSaveTimer.Elapsed += OnAutoSaveTimerElapsed;
            _autoSaveTimer.AutoReset = true;
            _autoSaveTimer.Start();

            Load();
        }

        private void OnAutoSaveTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            if (_isDirty)
            {
                Save();
            }
        }

        internal bool Save()
        {
            lock (_lock)
            {
                try
                {
                    string json = JsonSerializer.Serialize(Config, BaseConfig.JsonSerializerOptions);
                    File.WriteAllText(configPath, json);
                    _isDirty = false;
                    return true;
                }
                catch (Exception e)
                {
                    Globals.Log($"[TBAC] Ошибка сохранения конфига {configPath}: {e.Message}");
                    return false;
                }
            }
        }

        internal void MarkDirty()
        {
            _isDirty = true;
        }

        internal bool Load()
        {
            if (File.Exists(configPath) == false)
            {
                Save();
                return false;
            }

            try
            {
                string json = File.ReadAllText(configPath);
                T? possibleConfig = JsonSerializer.Deserialize<T>(json, BaseConfig.JsonSerializerOptions);

                if (possibleConfig == null)
                {
                    return false;
                }

                Config = possibleConfig;
                _isDirty = false;
                return true;
            }
            catch (Exception e)
            {
                Globals.Log($"[TBAC] Ошибка загрузки конфига {configPath}: {e.Message}");
                return false;
            }
        }

        public void Dispose()
        {
            _autoSaveTimer.Stop();
            _autoSaveTimer.Dispose();
            Save();
        }
    }
}
