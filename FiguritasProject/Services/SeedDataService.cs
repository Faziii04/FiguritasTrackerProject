using Npgsql;

namespace FiguritasProject.Services;

/// <summary>
/// Seeds the database with 2026 World Cup teams and placeholder stickers.
/// Run this once to populate initial data.
/// </summary>
public static class SeedDataService
{
    public static async Task SeedAsync()
    {
        var connectionString = DatabaseConnection.GetConnectionString();

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        // Check if data already exists
        await using var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM \"Team\"", conn);
        var teamCount = (long)(await checkCmd.ExecuteScalarAsync() ?? 0);
        if (teamCount > 0)
        {
            Console.WriteLine($"Database already has {teamCount} teams. Skipping seed.");
            return;
        }

        Console.WriteLine("Seeding 2026 World Cup data...");

        // 2026 World Cup qualified teams (48 teams) with country and FIFA group
        var teams = new (string name, string country, string group)[]
        {
            // Group A
            ("USA", "United States", "A"),
            ("Canada", "Canada", "A"),
            ("Mexico", "Mexico", "A"),
            ("Panama", "Panama", "A"),
            // Group B
            ("Argentina", "Argentina", "B"),
            ("Brazil", "Brazil", "B"),
            ("Uruguay", "Uruguay", "B"),
            ("Ecuador", "Ecuador", "B"),
            // Group C
            ("England", "England", "C"),
            ("France", "France", "C"),
            ("Spain", "Spain", "C"),
            ("Portugal", "Portugal", "C"),
            // Group D
            ("Germany", "Germany", "D"),
            ("Netherlands", "Netherlands", "D"),
            ("Italy", "Italy", "D"),
            ("Croatia", "Croatia", "D"),
            // Group E
            ("Belgium", "Belgium", "E"),
            ("Switzerland", "Switzerland", "E"),
            ("Denmark", "Denmark", "E"),
            ("Austria", "Austria", "E"),
            // Group F
            ("Japan", "Japan", "F"),
            ("South Korea", "South Korea", "F"),
            ("Australia", "Australia", "F"),
            ("Iran", "Iran", "F"),
            // Group G
            ("Morocco", "Morocco", "G"),
            ("Senegal", "Senegal", "G"),
            ("Nigeria", "Nigeria", "G"),
            ("Egypt", "Egypt", "G"),
            // Group H
            ("Colombia", "Colombia", "H"),
            ("Paraguay", "Paraguay", "H"),
            ("Chile", "Chile", "H"),
            ("Peru", "Peru", "H"),
            // Group I
            ("Costa Rica", "Costa Rica", "I"),
            ("Jamaica", "Jamaica", "I"),
            ("Saudi Arabia", "Saudi Arabia", "I"),
            ("Qatar", "Qatar", "I"),
            // Group J
            ("Serbia", "Serbia", "J"),
            ("Turkey", "Turkey", "J"),
            ("Ukraine", "Ukraine", "J"),
            ("Sweden", "Sweden", "J"),
            // Group K
            ("Tunisia", "Tunisia", "K"),
            ("Algeria", "Algeria", "K"),
            ("Cameroon", "Cameroon", "K"),
            ("Ghana", "Ghana", "K"),
            // Group L
            ("New Zealand", "New Zealand", "L"),
            ("Iraq", "Iraq", "L"),
            ("Ivory Coast", "Ivory Coast", "L"),
            ("Norway", "Norway", "L"),
        };

        var positions = new[] { "GK", "DEF", "MID", "FWD" };
        var firstNames = new[] { "James", "Carlos", "Lucas", "Hugo", "Marco", "Diego", "Alex", "Santiago", "Rafael", "Omar",
                                  "Yuki", "Min", "Hassan", "Ali", "Kofi", "Amadou", "Thabo", "Kwame", "Joao", "Pedro" };
        var lastNames = new[] { "Silva", "Santos", "Rodriguez", "Martinez", "Garcia", "Lopez", "Fernandez", "Gonzalez",
                                 "Perez", "Kim", "Tanaka", "Muller", "Schmidt", "Johnson", "Williams", "Brown", "Davis",
                                 "Wilson", "Anderson", "Taylor" };

        var teamIds = new List<int>();

        // Insert teams
        foreach (var (name, country, group) in teams)
        {
            await using var teamCmd = new NpgsqlCommand(
                "INSERT INTO \"Team\" (name, country, fifa_group) VALUES (@name, @country, @fifaGroup) RETURNING id",
                conn);
            teamCmd.Parameters.AddWithValue("name", name);
            teamCmd.Parameters.AddWithValue("country", country);
            teamCmd.Parameters.AddWithValue("fifaGroup", group);
            var teamId = (int)(await teamCmd.ExecuteScalarAsync() ?? 0);
            teamIds.Add(teamId);

            // Insert 15 stickers per team (GK, DEF, MID, FWD)
            var rng = new Random(teamId); // deterministic seed per team
            var usedNames = new HashSet<string>();

            for (int i = 0; i < 15; i++)
            {
                string playerName;
                do
                {
                    var first = firstNames[rng.Next(firstNames.Length)];
                    var last = lastNames[rng.Next(lastNames.Length)];
                    playerName = $"{first} {last}";
                } while (!usedNames.Add(playerName));

                var position = positions[i switch
                {
                    < 2 => 0,    // 2 GKs
                    < 7 => 1,    // 5 DEFs
                    < 12 => 2,   // 5 MIDs
                    _ => 3       // 3 FWDs
                }];

                await using var stickerCmd = new NpgsqlCommand(
                    "INSERT INTO \"Sticker\" (player_name, position, team_id) VALUES (@name, @position, @teamId)",
                    conn);
                stickerCmd.Parameters.AddWithValue("name", playerName);
                stickerCmd.Parameters.AddWithValue("position", position);
                stickerCmd.Parameters.AddWithValue("teamId", teamId);
                await stickerCmd.ExecuteNonQueryAsync();
            }
        }

        Console.WriteLine($"Seeded {teams.Length} teams with {teams.Length * 15} stickers.");
    }
}
