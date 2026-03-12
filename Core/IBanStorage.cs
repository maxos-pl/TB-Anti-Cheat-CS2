using CounterStrikeSharp.API.Modules.Entities;

namespace TBAntiCheat.Core
{
    public class BanMetadata
    {
        public required SteamID SteamID { get; set; }
        public required string Reason { get; set; }
        public required string LastKnownUsername { get; set; }
        public DateTime BanDate { get; set; } = DateTime.UtcNow;
        public string MapName { get; set; } = string.Empty;
        public int RoundsPlayed { get; set; }
        public string EvidenceDemoPath { get; set; } = string.Empty;
        public string DetectedModules { get; set; } = string.Empty;
    }

    public interface IBanStorage
    {
        Task InitializeAsync();
        Task<bool> IsPlayerBannedAsync(SteamID steamID);
        Task<bool> BanPlayerAsync(BanMetadata metadata);
        Task<string?> GetBanReasonAsync(SteamID steamID);
        Task<IEnumerable<BanMetadata>> GetBanHistoryAsync(SteamID steamID);
        Task<IEnumerable<BanMetadata>> GetAllBansAsync();
        Task<bool> UnbanPlayerAsync(SteamID steamID);
        Task<int> GetTotalBansCountAsync();
    }
}
