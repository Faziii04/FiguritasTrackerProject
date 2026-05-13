using Npgsql;
using FiguritasProject.Models;

namespace FiguritasProject.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        _connectionString = DatabaseConnection.GetConnectionString();
    }

    #region Teams

    public async Task<List<Team>> GetAllTeamsAsync()
    {
        var teams = new List<Team>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT id, name, country, fifa_group FROM \"Team\" ORDER BY name", conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            teams.Add(new Team
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Country = reader.IsDBNull(2) ? null : reader.GetString(2),
                FifaGroup = reader.IsDBNull(3) ? null : reader.GetString(3)
            });
        }

        return teams;
    }

    public async Task<Team?> GetTeamByIdAsync(int teamId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT id, name, country, fifa_group FROM \"Team\" WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", teamId);

        await using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Team
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Country = reader.IsDBNull(2) ? null : reader.GetString(2),
                FifaGroup = reader.IsDBNull(3) ? null : reader.GetString(3)
            };
        }

        return null;
    }

    public async Task<Team> CreateTeamAsync(string name, string? country, string? fifaGroup)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "INSERT INTO \"Team\" (name, country, fifa_group) VALUES (@name, @country, @fifaGroup) RETURNING id",
            conn);
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("country", (object?)country ?? DBNull.Value);
        cmd.Parameters.AddWithValue("fifaGroup", (object?)fifaGroup ?? DBNull.Value);

        var id = (int)(await cmd.ExecuteScalarAsync() ?? 0);

        return new Team { Id = id, Name = name, Country = country, FifaGroup = fifaGroup };
    }

    #endregion

    #region Stickers

    public async Task<List<Sticker>> GetAllStickersAsync()
    {
        var stickers = new List<Sticker>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            @"SELECT s.id, s.player_name, s.position, s.team_id,
                     t.id, t.name, t.country, t.fifa_group
              FROM ""Sticker"" s
              JOIN ""Team"" t ON s.team_id = t.id
              ORDER BY t.name, s.player_name", conn);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            stickers.Add(MapSticker(reader));
        }

        return stickers;
    }

    public async Task<List<Sticker>> GetStickersByTeamAsync(int teamId)
    {
        var stickers = new List<Sticker>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            @"SELECT s.id, s.player_name, s.position, s.team_id,
                     t.id, t.name, t.country, t.fifa_group
              FROM ""Sticker"" s
              JOIN ""Team"" t ON s.team_id = t.id
              WHERE s.team_id = @teamId
              ORDER BY s.player_name", conn);
        cmd.Parameters.AddWithValue("teamId", teamId);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            stickers.Add(MapSticker(reader));
        }

        return stickers;
    }

    public async Task<Sticker> CreateStickerAsync(string playerName, string? position, int teamId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "INSERT INTO \"Sticker\" (player_name, position, team_id) VALUES (@playerName, @position, @teamId) RETURNING id",
            conn);
        cmd.Parameters.AddWithValue("playerName", playerName);
        cmd.Parameters.AddWithValue("position", (object?)position ?? DBNull.Value);
        cmd.Parameters.AddWithValue("teamId", teamId);

        var id = (int)(await cmd.ExecuteScalarAsync() ?? 0);

        return new Sticker { Id = id, PlayerName = playerName, Position = position, TeamId = teamId };
    }

    public async Task UpdateStickerAsync(int stickerId, string playerName, string? position, int teamId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "UPDATE \"Sticker\" SET player_name = @playerName, position = @position, team_id = @teamId WHERE id = @id",
            conn);
        cmd.Parameters.AddWithValue("id", stickerId);
        cmd.Parameters.AddWithValue("playerName", playerName);
        cmd.Parameters.AddWithValue("position", (object?)position ?? DBNull.Value);
        cmd.Parameters.AddWithValue("teamId", teamId);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteStickerAsync(int stickerId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand("DELETE FROM \"Sticker\" WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", stickerId);

        await cmd.ExecuteNonQueryAsync();
    }

    #endregion

    #region User Collection

    public async Task<List<UserCollection>> GetUserCollectionAsync(int userId)
    {
        var collection = new List<UserCollection>();

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            @"SELECT uc.user_id, uc.sticker_id, uc.cantidad,
                     s.id, s.player_name, s.position, s.team_id,
                     t.id, t.name, t.country, t.fifa_group
              FROM ""UserCollection"" uc
              JOIN ""Sticker"" s ON uc.sticker_id = s.id
              JOIN ""Team"" t ON s.team_id = t.id
              WHERE uc.user_id = @userId", conn);
        cmd.Parameters.AddWithValue("userId", userId);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            collection.Add(new UserCollection
            {
                UserId = reader.GetInt32(0),
                StickerId = reader.GetInt32(1),
                Cantidad = reader.GetInt32(2),
                Sticker = new Sticker
                {
                    Id = reader.GetInt32(3),
                    PlayerName = reader.GetString(4),
                    Position = reader.IsDBNull(5) ? null : reader.GetString(5),
                    TeamId = reader.GetInt32(6),
                    Team = new Team
                    {
                        Id = reader.GetInt32(7),
                        Name = reader.GetString(8),
                        Country = reader.IsDBNull(9) ? null : reader.GetString(9),
                        FifaGroup = reader.IsDBNull(10) ? null : reader.GetString(10)
                    }
                }
            });
        }

        return collection;
    }

    public async Task<int> GetUserCollectionQuantityAsync(int userId, int stickerId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT cantidad FROM \"UserCollection\" WHERE user_id = @userId AND sticker_id = @stickerId",
            conn);
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("stickerId", stickerId);

        var result = await cmd.ExecuteScalarAsync();
        return result is int qty ? qty : 0;
    }

    public async Task UpsertCollectionAsync(int userId, int stickerId, int cantidad)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        // Check if record exists
        await using var checkCmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM \"UserCollection\" WHERE user_id = @userId AND sticker_id = @stickerId",
            conn);
        checkCmd.Parameters.AddWithValue("userId", userId);
        checkCmd.Parameters.AddWithValue("stickerId", stickerId);

        var exists = (long)(await checkCmd.ExecuteScalarAsync() ?? 0) > 0;

        if (exists)
        {
            if (cantidad <= 0)
            {
                // Remove from collection if quantity is 0 or negative
                await using var delCmd = new NpgsqlCommand(
                    "DELETE FROM \"UserCollection\" WHERE user_id = @userId AND sticker_id = @stickerId",
                    conn);
                delCmd.Parameters.AddWithValue("userId", userId);
                delCmd.Parameters.AddWithValue("stickerId", stickerId);
                await delCmd.ExecuteNonQueryAsync();
            }
            else
            {
                await using var updCmd = new NpgsqlCommand(
                    "UPDATE \"UserCollection\" SET cantidad = @cantidad WHERE user_id = @userId AND sticker_id = @stickerId",
                    conn);
                updCmd.Parameters.AddWithValue("userId", userId);
                updCmd.Parameters.AddWithValue("stickerId", stickerId);
                updCmd.Parameters.AddWithValue("cantidad", cantidad);
                await updCmd.ExecuteNonQueryAsync();
            }
        }
        else if (cantidad > 0)
        {
            await using var insCmd = new NpgsqlCommand(
                "INSERT INTO \"UserCollection\" (user_id, sticker_id, cantidad) VALUES (@userId, @stickerId, @cantidad)",
                conn);
            insCmd.Parameters.AddWithValue("userId", userId);
            insCmd.Parameters.AddWithValue("stickerId", stickerId);
            insCmd.Parameters.AddWithValue("cantidad", cantidad);
            await insCmd.ExecuteNonQueryAsync();
        }
    }

    #endregion

    #region Stats

    public async Task<(int totalStickers, int owned, int repeated, int missing)> GetCollectionStatsAsync(int userId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        // Total stickers in album
        await using var totalCmd = new NpgsqlCommand("SELECT COUNT(*) FROM \"Sticker\"", conn);
        var totalStickers = (long)(await totalCmd.ExecuteScalarAsync() ?? 0);

        // Owned (cantidad >= 1)
        await using var ownedCmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM \"UserCollection\" WHERE user_id = @userId AND cantidad >= 1", conn);
        ownedCmd.Parameters.AddWithValue("userId", userId);
        var owned = (long)(await ownedCmd.ExecuteScalarAsync() ?? 0);

        // Repeated (cantidad > 1)
        await using var repeatedCmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM \"UserCollection\" WHERE user_id = @userId AND cantidad > 1", conn);
        repeatedCmd.Parameters.AddWithValue("userId", userId);
        var repeated = (long)(await repeatedCmd.ExecuteScalarAsync() ?? 0);

        // Missing (stickers not in collection)
        var missing = totalStickers - owned;

        return ((int)totalStickers, (int)owned, (int)repeated, (int)missing);
    }

    #endregion

    #region Users

    public async Task<User?> AuthenticateUserAsync(string username, string password)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "SELECT id, username, pass FROM \"User\" WHERE username = @username AND pass = @password",
            conn);
        cmd.Parameters.AddWithValue("username", username);
        cmd.Parameters.AddWithValue("password", password);

        await using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new User
            {
                Id = reader.GetInt32(0),
                Username = reader.GetString(1),
                Pass = reader.GetString(2)
            };
        }

        return null;
    }

    public async Task<User> CreateUserAsync(string username, string password)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            "INSERT INTO \"User\" (username, pass) VALUES (@username, @password) RETURNING id",
            conn);
        cmd.Parameters.AddWithValue("username", username);
        cmd.Parameters.AddWithValue("password", password);

        var id = (int)(await cmd.ExecuteScalarAsync() ?? 0);

        return new User { Id = id, Username = username, Pass = password };
    }

    #endregion

    #region Helpers

    private static Sticker MapSticker(NpgsqlDataReader reader)
    {
        return new Sticker
        {
            Id = reader.GetInt32(0),
            PlayerName = reader.GetString(1),
            Position = reader.IsDBNull(2) ? null : reader.GetString(2),
            TeamId = reader.GetInt32(3),
            Team = new Team
            {
                Id = reader.GetInt32(4),
                Name = reader.GetString(5),
                Country = reader.IsDBNull(6) ? null : reader.GetString(6),
                FifaGroup = reader.IsDBNull(7) ? null : reader.GetString(7)
            }
        };
    }

    #endregion
}
