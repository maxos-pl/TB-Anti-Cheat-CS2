using CounterStrikeSharp.API;
using TBAntiCheat.Core;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TBAntiCheat.Integration
{
    internal class DiscordIntegration
    {
        private class WebhookData
        {
#pragma warning disable IDE1006 // Naming Styles
            public string username { get; set; } = "TB Anti-Cheat";
            public string content { get; set; } = string.Empty;
            public List<Embed>? embeds { get; set; }
#pragma warning restore IDE1006 // Naming Styles
        }

        private class Embed
        {
            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;

            [JsonPropertyName("description")]
            public string? Description { get; set; }

            [JsonPropertyName("color")]
            public int Color { get; set; }

            [JsonPropertyName("fields")]
            public List<EmbedField>? Fields { get; set; }

            [JsonPropertyName("footer")]
            public EmbedFooter? Footer { get; set; }

            [JsonPropertyName("timestamp")]
            public string? Timestamp { get; set; }

            [JsonPropertyName("thumbnail")]
            public EmbedThumbnail? Thumbnail { get; set; }
        }

        private class EmbedField
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;

            [JsonPropertyName("value")]
            public string Value { get; set; } = string.Empty;

            [JsonPropertyName("inline")]
            public bool Inline { get; set; }
        }

        private class EmbedFooter
        {
            [JsonPropertyName("text")]
            public string Text { get; set; } = string.Empty;

            [JsonPropertyName("icon_url")]
            public string? IconUrl { get; set; }
        }

        private class EmbedThumbnail
        {
            [JsonPropertyName("url")]
            public string Url { get; set; } = string.Empty;
        }

        private class DetectionInfo
        {
            public string ModuleName { get; set; } = string.Empty;
            public string PlayerName { get; set; } = string.Empty;
            public string SteamId { get; set; } = string.Empty;
            public string SteamAvatar { get; set; } = string.Empty;
            public string Weapon { get; set; } = string.Empty;
            public string Reason { get; set; } = string.Empty;
            public DateTime Time { get; set; }
            public string MapName { get; set; } = string.Empty;
        }

        private static HttpClient? webClient;
        private static string webClientAddress = string.Empty;
        private static readonly JsonSerializerOptions JsonSerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        internal static bool InitializeWebhook()
        {
            ulong id = GeneralConfig.GetGeneralConfig().Config.DiscordWebhookID;
            string token = GeneralConfig.GetGeneralConfig().Config.DiscordWebhookToken;

            if (id == 0 || string.IsNullOrEmpty(token))
            {
                Globals.Log("[TBAC] Discord webhook не настроен ('id' или 'token' не заданы)");
                return false;
            }

            webClient = new HttpClient();
            webClientAddress = $"https://discordapp.com/api/webhooks/{id}/{token}";

            if (GeneralConfig.GetGeneralConfig().Config.DiscordWebhookStartMessage)
            {
                _ = SendStartupMessageAsync();
            }

            return true;
        }

        private static async Task SendStartupMessageAsync()
        {
            var embed = new Embed
            {
                Title = "🛡️ TB Anti-Cheat запущен",
                Description = $"Сервер: **{Server.MapName}**",
                Color = 3066993,
                Footer = new EmbedFooter { Text = "TB Anti-Cheat v" + GetPluginVersion() },
                Timestamp = DateTime.UtcNow.ToString("o")
            };

            await SendWebhookAsync(embeds: new List<Embed> { embed });
        }

        internal static void SendDetectionAlert(DetectionMetadata metadata, PlayerData player)
        {
            _ = SendDetectionAlertAsync(metadata, player);
        }

        private static async Task SendDetectionAlertAsync(DetectionMetadata metadata, PlayerData player)
        {
            if (webClient == null)
            {
                Globals.Log("[TBAC] Discord webhook не инициализирован");
                return;
            }

            var detectionInfo = new DetectionInfo
            {
                ModuleName = metadata.module.Name,
                PlayerName = player.PlayerName,
                SteamId = player.SteamID,
                SteamAvatar = GetSteamAvatarUrl(player.SteamID),
                Weapon = player.GetWeapon()?.DesignerName ?? "Неизвестно",
                Reason = metadata.reason,
                Time = metadata.time,
                MapName = Server.MapName
            };

            var embed = new Embed
            {
                Title = "🚨 ОБНАРУЖЕН ЧИТЕР",
                Color = 15158332,
                Fields = new List<EmbedField>
                {
                    new EmbedField { Name = "👤 Игрок", Value = $"**{detectionInfo.PlayerName}**", Inline = true },
                    new EmbedField { Name = "🎮 Модуль", Value = $"**{detectionInfo.ModuleName}**", Inline = true },
                    new EmbedField { Name = "🔫 Оружие", Value = $"`{detectionInfo.Weapon}`", Inline = true },
                    new EmbedField { Name = "📋 Причина", Value = $"```{detectionInfo.Reason}```", Inline = false },
                    new EmbedField { Name = "🆔 SteamID", Value = $"`{detectionInfo.SteamId}`", Inline = true },
                    new EmbedField { Name = "🗺️ Карта", Value = $"`{detectionInfo.MapName}`", Inline = true },
                    new EmbedField { Name = "⏰ Время", Value = $"<t:{GetUnixTimestamp(detectionInfo.Time)}:F>", Inline = true }
                },
                Footer = new EmbedFooter { Text = "TB Anti-Cheat • Автоматическое обнаружение" },
                Timestamp = detectionInfo.Time.ToUniversalTime().ToString("o"),
                Thumbnail = new EmbedThumbnail { Url = detectionInfo.SteamAvatar }
            };

            await SendWebhookAsync(embeds: new List<Embed> { embed });
        }

        private static async Task SendWebhookAsync(string? content = null, List<Embed>? embeds = null)
        {
            if (webClient == null)
            {
                Globals.Log("[TBAC] Невозможно отправить webhook (не инициализирован)");
                return;
            }

            var webhookData = new WebhookData
            {
                content = content ?? string.Empty,
                embeds = embeds
            };

            try
            {
                string json = JsonSerializer.Serialize(webhookData, JsonSerializerOptions);
                using var httpContent = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                
                HttpResponseMessage response = await webClient.PostAsync(webClientAddress, httpContent);

                if (response.StatusCode != System.Net.HttpStatusCode.OK &&
                    response.StatusCode != System.Net.HttpStatusCode.NoContent)
                {
                    string errorContent = await response.Content.ReadAsStringAsync();
                    Globals.Log($"[TBAC] Discord ошибка: {response.StatusCode} - {errorContent}");
                }
            }
            catch (Exception e)
            {
                Globals.Log($"[TBAC] Ошибка отправки webhook: {e.Message}");
            }
        }

        private static string GetSteamAvatarUrl(string steamId)
        {
            if (ulong.TryParse(steamId, out var steamId64))
            {
                return $"https://avatars.steamstatic.com/{steamId64}_full.jpg";
            }
            return string.Empty;
        }

        private static long GetUnixTimestamp(DateTime dateTime)
        {
            return ((DateTimeOffset)dateTime).ToUnixTimeSeconds();
        }

        private static string GetPluginVersion()
        {
            return typeof(DiscordIntegration).Assembly.GetName().Version?.ToString() ?? "0.0.0";
        }
    }
}
