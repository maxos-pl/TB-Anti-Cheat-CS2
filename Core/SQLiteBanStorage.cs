using CounterStrikeSharp.API.Modules.Entities;
using Microsoft.Data.Sqlite;

namespace TBAntiCheat.Core
{
    internal class SQLiteBanStorage : IBanStorage
    {
        private readonly string _connectionString;
        private bool _initialized = false;

        public SQLiteBanStorage(string dbPath)
        {
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = dbPath,
                Mode = SqliteOpenMode.ReadWriteCreate
            }.ToString();
        }

        public async Task InitializeAsync()
        {
            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Bans (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SteamId64 TEXT NOT NULL UNIQUE,
                    Reason TEXT NOT NULL,
                    LastKnownUsername TEXT NOT NULL,
                    BanDate TEXT NOT NULL,
                    MapName TEXT,
                    RoundsPlayed INTEGER DEFAULT 0,
                    EvidenceDemoPath TEXT,
                    DetectedModules TEXT,
                    CreatedAt TEXT NOT NULL
                );

                CREATE INDEX IF NOT EXISTS IX_Bans_SteamId64 ON Bans(SteamId64);
            ";

            await command.ExecuteNonQueryAsync();
            _initialized = true;
        }

        public async Task<bool> IsPlayerBannedAsync(SteamID steamID)
        {
            if (!_initialized) await InitializeAsync();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Bans WHERE SteamId64 = @SteamId";
            command.Parameters.AddWithValue("@SteamId", steamID.SteamId64.ToString());

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result ?? 0) > 0;
        }

        public async Task<bool> BanPlayerAsync(BanMetadata metadata)
        {
            if (!_initialized) await InitializeAsync();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT OR REPLACE INTO Bans 
                (SteamId64, Reason, LastKnownUsername, BanDate, MapName, RoundsPlayed, EvidenceDemoPath, DetectedModules, CreatedAt)
                VALUES 
                (@SteamId, @Reason, @Username, @BanDate, @MapName, @RoundsPlayed, @DemoPath, @Modules, @CreatedAt)
            ";

            command.Parameters.AddWithValue("@SteamId", metadata.SteamID.SteamId64.ToString());
            command.Parameters.AddWithValue("@Reason", metadata.Reason);
            command.Parameters.AddWithValue("@Username", metadata.LastKnownUsername);
            command.Parameters.AddWithValue("@BanDate", metadata.BanDate.ToString("o"));
            command.Parameters.AddWithValue("@MapName", metadata.MapName);
            command.Parameters.AddWithValue("@RoundsPlayed", metadata.RoundsPlayed);
            command.Parameters.AddWithValue("@DemoPath", metadata.EvidenceDemoPath);
            command.Parameters.AddWithValue("@Modules", metadata.DetectedModules);
            command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow.ToString("o"));

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<string?> GetBanReasonAsync(SteamID steamID)
        {
            if (!_initialized) await InitializeAsync();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT Reason FROM Bans WHERE SteamId64 = @SteamId";
            command.Parameters.AddWithValue("@SteamId", steamID.SteamId64.ToString());

            var result = await command.ExecuteScalarAsync();
            return result?.ToString();
        }

        public async Task<IEnumerable<BanMetadata>> GetBanHistoryAsync(SteamID steamID)
        {
            if (!_initialized) await InitializeAsync();

            var bans = new List<BanMetadata>();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM Bans WHERE SteamId64 = @SteamId ORDER BY BanDate DESC";
            command.Parameters.AddWithValue("@SteamId", steamID.SteamId64.ToString());

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                bans.Add(new BanMetadata
                {
                    SteamID = new SteamID(ulong.Parse(reader.GetString(1))),
                    Reason = reader.GetString(2),
                    LastKnownUsername = reader.GetString(3),
                    BanDate = DateTime.Parse(reader.GetString(4)),
                    MapName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    RoundsPlayed = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                    EvidenceDemoPath = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                    DetectedModules = reader.IsDBNull(8) ? string.Empty : reader.GetString(8)
                });
            }

            return bans;
        }

        public async Task<IEnumerable<BanMetadata>> GetAllBansAsync()
        {
            if (!_initialized) await InitializeAsync();

            var bans = new List<BanMetadata>();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM Bans ORDER BY BanDate DESC";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                bans.Add(new BanMetadata
                {
                    SteamID = new SteamID(ulong.Parse(reader.GetString(1))),
                    Reason = reader.GetString(2),
                    LastKnownUsername = reader.GetString(3),
                    BanDate = DateTime.Parse(reader.GetString(4)),
                    MapName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    RoundsPlayed = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                    EvidenceDemoPath = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                    DetectedModules = reader.IsDBNull(8) ? string.Empty : reader.GetString(8)
                });
            }

            return bans;
        }

        public async Task<bool> UnbanPlayerAsync(SteamID steamID)
        {
            if (!_initialized) await InitializeAsync();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Bans WHERE SteamId64 = @SteamId";
            command.Parameters.AddWithValue("@SteamId", steamID.SteamId64.ToString());

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<int> GetTotalBansCountAsync()
        {
            if (!_initialized) await InitializeAsync();

            await using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Bans";

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result ?? 0);
        }
    }
}
