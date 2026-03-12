using System.Net;
using System.Text;
using System.Text.Json;
using CounterStrikeSharp.API;
using TBAntiCheat.Core;

namespace TBAntiCheat.Handlers
{
    internal class WebPanelConfig
    {
        public bool Enabled { get; set; } = true;
        public int Port { get; set; } = 8080;
        public string Password { get; set; } = "admin";
        public bool RequirePassword { get; set; } = true;
    }

    internal static class WebPanelServer
    {
        private static HttpListener? _listener;
        private static bool _isRunning = false;
        private static WebPanelConfig _config = null!;
        private static string _webDirectory = string.Empty;

        public static void Initialize()
        {
            _webDirectory = Path.Combine(Globals.GetModuleDirectory(), "WebPanel");
            Directory.CreateDirectory(_webDirectory);

            // Загружаем или создаём конфиг
            var configPath = Path.Combine(_webDirectory, "panel.json");
            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                _config = JsonSerializer.Deserialize<WebPanelConfig>(json) ?? new WebPanelConfig();
            }
            else
            {
                _config = new WebPanelConfig();
                SaveConfig(configPath);
            }

            if (_config.Enabled)
            {
                StartServer();
            }

            Globals.Log($"[TBAC] WebPanel инициализирован (порт: {_config.Port})");
        }

        private static void SaveConfig(string path)
        {
            var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        public static void StartServer()
        {
            if (_isRunning) return;

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://*:{_config.Port}/");
                _listener.Prefixes.Add($"http://localhost:{_config.Port}/");
                _listener.Start();

                _isRunning = true;
                Globals.Log($"[TBAC] WebPanel запущен на http://*:{_config.Port}/");

                Task.Run(() => HandleRequests());
            }
            catch (Exception e)
            {
                Globals.Log($"[TBAC] Ошибка запуска WebPanel: {e.Message}");
            }
        }

        public static void StopServer()
        {
            if (!_isRunning || _listener == null) return;

            try
            {
                _listener.Stop();
                _listener.Close();
                _isRunning = false;
                Globals.Log($"[TBAC] WebPanel остановлен");
            }
            catch (Exception e)
            {
                Globals.Log($"[TBAC] Ошибка остановки WebPanel: {e.Message}");
            }
        }

        private static async Task HandleRequests()
        {
            while (_isRunning && _listener != null)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = ProcessRequestAsync(context);
                }
                catch (Exception e)
                {
                    if (_isRunning)
                    {
                        Globals.Log($"[TBAC] Ошибка обработки запроса: {e.Message}");
                    }
                }
            }
        }

        private static async Task ProcessRequestAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            // CORS headers
            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");

            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 200;
                response.Close();
                return;
            }

            // Проверка авторизации для API
            if (request.Url!.AbsolutePath.StartsWith("/api/") && request.Url.AbsolutePath != "/api/login")
            {
                if (_config.RequirePassword)
                {
                    var authHeader = request.Headers["Authorization"];
                    if (string.IsNullOrEmpty(authHeader) || !ValidateAuth(authHeader))
                    {
                        response.StatusCode = 401;
                        var unauthorized = Encoding.UTF8.GetBytes("{\"error\": \"Unauthorized\"}");
                        response.ContentType = "application/json";
                        response.ContentLength64 = unauthorized.Length;
                        await response.OutputStream.WriteAsync(unauthorized);
                        response.Close();
                        return;
                    }
                }
            }

            // Маршрутизация
            try
            {
                await RouteRequestAsync(context);
            }
            catch (Exception e)
            {
                Globals.Log($"[TBAC] Ошибка маршрутизации: {e.Message}");
                response.StatusCode = 500;
                var error = Encoding.UTF8.GetBytes($"{{\"error\": \"{e.Message}\"}}");
                response.ContentType = "application/json";
                response.ContentLength64 = error.Length;
                await response.OutputStream.WriteAsync(error);
                response.Close();
            }
        }

        private static bool ValidateAuth(string authHeader)
        {
            if (authHeader.StartsWith("Bearer "))
            {
                var token = authHeader.Substring(7);
                return token == _config.Password;
            }
            return false;
        }

        private static async Task RouteRequestAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            var path = request.Url!.AbsolutePath;

            // API routes
            if (path == "/api/login")
            {
                await HandleLogin(context);
                return;
            }

            if (path == "/api/status")
            {
                await HandleApiStatus(context);
                return;
            }

            if (path == "/api/players")
            {
                await HandleApiPlayers(context);
                return;
            }

            if (path == "/api/stats")
            {
                await HandleApiStats(context);
                return;
            }

            if (path == "/api/bans")
            {
                await HandleApiBans(context);
                return;
            }

            if (path == "/api/modules")
            {
                await HandleApiModules(context);
                return;
            }

            if (path == "/api/config")
            {
                await HandleApiConfig(context);
                return;
            }

            // Static files
            await ServeStaticFile(context);
        }

        private static async Task HandleLogin(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            using var reader = new StreamReader(request.InputStream);
            var body = await reader.ReadToEndAsync();
            
            var data = JsonSerializer.Deserialize<JsonElement>(body);
            var password = data.GetProperty("password").GetString();

            if (password == _config.Password)
            {
                response.StatusCode = 200;
                var result = Encoding.UTF8.GetBytes($"{{\"success\": true, \"token\": \"{_config.Password}\"}}");
                response.ContentType = "application/json";
                response.ContentLength64 = result.Length;
                await response.OutputStream.WriteAsync(result);
            }
            else
            {
                response.StatusCode = 401;
                var result = Encoding.UTF8.GetBytes("{\"success\": false, \"error\": \"Invalid password\"}");
                response.ContentType = "application/json";
                response.ContentLength64 = result.Length;
                await response.OutputStream.WriteAsync(result);
            }
            response.Close();
        }

        private static async Task HandleApiStatus(HttpListenerContext context)
        {
            var response = context.Response;
            var status = new
            {
                version = "0.5.0",
                isRunning = true,
                playerCount = Globals.Players.Count(p => p != null && !p.IsBot),
                maxPlayers = Server.MaxPlayers,
                mapName = Server.MapName,
                uptime = DateTime.Now.ToString("o")
            };

            var json = JsonSerializer.Serialize(status);
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private static async Task HandleApiPlayers(HttpListenerContext context)
        {
            var response = context.Response;
            var players = Globals.Players
                .Where(p => p != null && !p.IsBot)
                .Select(p => new
                {
                    index = p!.Index,
                    name = p.PlayerName,
                    steamId = p.SteamID,
                    isAlive = p.Pawn.Health > 0,
                    team = p.Pawn.TeamNum
                })
                .ToList();

            var json = JsonSerializer.Serialize(players);
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private static async Task HandleApiStats(HttpListenerContext context)
        {
            var response = context.Response;
            
            // Получаем все статистики
            var allStats = new List<object>();
            for (int i = 0; i < Globals.Players.Length; i++)
            {
                var player = Globals.GetPlayer(i);
                if (player != null && !player.IsBot)
                {
                    var stats = Globals.GetPlayerStats(i);
                    if (stats != null && stats.TotalDetections > 0)
                    {
                        allStats.Add(new
                        {
                            playerIndex = player.Index,
                            playerName = player.PlayerName,
                            steamId = player.SteamID,
                            totalDetections = stats.TotalDetections,
                            moduleDetections = stats.ModuleDetections,
                            firstActivity = stats.FirstSuspiciousActivity.ToString("o"),
                            lastActivity = stats.LastSuspiciousActivity.ToString("o")
                        });
                    }
                }
            }

            var json = JsonSerializer.Serialize(allStats);
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private static async Task HandleApiBans(HttpListenerContext context)
        {
            var response = context.Response;
            var bans = await BanHandler.GetAllBansAsync();
            
            var banList = bans.Select(b => new
            {
                steamId = b.SteamID.SteamId64,
                reason = b.Reason,
                username = b.LastKnownUsername,
                banDate = b.BanDate.ToString("o"),
                mapName = b.MapName,
                detectedModules = b.DetectedModules
            }).ToList();

            var json = JsonSerializer.Serialize(banList);
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private static async Task HandleApiModules(HttpListenerContext context)
        {
            var response = context.Response;
            var modules = Globals.Modules.Select(m => new
            {
                name = m.Name,
                actionType = m.ActionType.ToString(),
                alertDiscord = m.AlertDiscord
            }).ToList();

            var json = JsonSerializer.Serialize(modules);
            var bytes = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes);
            response.Close();
        }

        private static async Task HandleApiConfig(HttpListenerContext context)
        {
            var response = context.Response;
            var request = context.Request;

            if (request.HttpMethod == "GET")
            {
                var config = new
                {
                    port = _config.Port,
                    enabled = _config.Enabled,
                    requirePassword = _config.RequirePassword
                };

                var json = JsonSerializer.Serialize(config);
                var bytes = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json";
                response.ContentLength64 = bytes.Length;
                await response.OutputStream.WriteAsync(bytes);
            }
            else if (request.HttpMethod == "POST")
            {
                using var reader = new StreamReader(request.InputStream);
                var body = await reader.ReadToEndAsync();
                var data = JsonSerializer.Deserialize<JsonElement>(body);

                if (data.TryGetProperty("port", out var portElem))
                    _config.Port = portElem.GetInt32();
                if (data.TryGetProperty("enabled", out var enabledElem))
                    _config.Enabled = enabledElem.GetBoolean();
                if (data.TryGetProperty("password", out var passElem))
                    _config.Password = passElem.GetString() ?? _config.Password;

                SaveConfig(Path.Combine(_webDirectory, "panel.json"));

                // Перезапуск сервера если порт изменился
                StopServer();
                if (_config.Enabled) StartServer();

                var json = JsonSerializer.Serialize(new { success = true });
                var bytes = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json";
                response.ContentLength64 = bytes.Length;
                await response.OutputStream.WriteAsync(bytes);
            }

            response.Close();
        }

        private static async Task ServeStaticFile(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            var path = request.Url!.AbsolutePath;
            if (path == "/") path = "/index.html";

            var filePath = Path.Combine(_webDirectory, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(filePath))
            {
                response.StatusCode = 404;
                var notFound = Encoding.UTF8.GetBytes("404 Not Found");
                response.ContentLength64 = notFound.Length;
                await response.OutputStream.WriteAsync(notFound);
                response.Close();
                return;
            }

            var extension = Path.GetExtension(filePath).ToLower();
            var contentType = extension switch
            {
                ".html" => "text/html",
                ".css" => "text/css",
                ".js" => "application/javascript",
                ".json" => "application/json",
                ".png" => "image/png",
                ".jpg" => "image/jpeg",
                ".gif" => "image/gif",
                ".svg" => "image/svg+xml",
                ".ico" => "image/x-icon",
                _ => "application/octet-stream"
            };

            var fileBytes = await File.ReadAllBytesAsync(filePath);
            response.ContentType = contentType;
            response.ContentLength64 = fileBytes.Length;
            response.Headers.Add("Cache-Control", "no-cache");
            await response.OutputStream.WriteAsync(fileBytes);
            response.Close();
        }

        public static string GetPanelUrl()
        {
            return $"http://localhost:{_config.Port}/";
        }
    }
}
