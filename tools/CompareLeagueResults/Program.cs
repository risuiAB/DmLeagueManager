using System.Text.Json;

var tables = new Dictionary<string, string[]>
{
    ["players"] = ["name"],
    ["seasons"] = ["name", "status", "deck_count", "rank_points"],
    ["tournaments"] = ["season_id", "name", "deck_count", "status"],
    ["season_players"] = ["season_id", "tournament_id", "player_id", "remaining_decks", "win_count", "lose_count", "rank", "total_points", "initial_points"],
    ["decks"] = ["player_id", "name"],
    ["tournament_decks"] = ["season_player_id", "deck_id", "status"],
    ["matches"] = ["season_id", "tournament_id", "winner_player_id", "loser_player_id", "winner_deck_id", "lost_deck_id", "first_player_id", "match_index", "memo", "played_at"],
    ["banned_cards"] = ["season_id", "card_name"]
};

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: CompareLeagueResults <baseline.json> <recalculated.json>");
    return 2;
}

try
{
    using var baseline = JsonDocument.Parse(File.ReadAllText(args[0]));
    using var recalculated = JsonDocument.Parse(File.ReadAllText(args[1]));
    var expected = ReadBackup(baseline.RootElement);
    var actual = ReadBackup(recalculated.RootElement);
    var differences = 0;
    foreach (var (table, fields) in tables)
    {
        foreach (var id in expected[table].Keys.Union(actual[table].Keys).Order())
        {
            if (!expected[table].TryGetValue(id, out var before) ||
                !actual[table].TryGetValue(id, out var after))
            {
                Console.WriteLine($"{table} id={id} exists in only one backup");
                differences++;
                continue;
            }

            foreach (var field in fields)
            {
                if (JsonElement.DeepEquals(before[Normalize(field)], after[Normalize(field)]))
                    continue;
                Console.WriteLine($"{table} id={id} field={field} differs");
                differences++;
            }
        }
    }

    if (differences != 0)
        return 1;

    Console.WriteLine($"Results and input data match across {expected["tournaments"].Count} tournament(s) and {expected["matches"].Count} match(es).");
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException or ArgumentException)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

Dictionary<string, Dictionary<int, Dictionary<string, JsonElement>>> ReadBackup(JsonElement root)
{
    var result = new Dictionary<string, Dictionary<int, Dictionary<string, JsonElement>>>();
    var backup = ReadObject(root);
    foreach (var (table, fields) in tables)
    {
        var rows = new Dictionary<int, Dictionary<string, JsonElement>>();
        foreach (var item in Require(backup, table).EnumerateArray())
        {
            var row = ReadObject(item);
            var id = Require(row, "id").GetInt32();
            foreach (var field in fields)
                Require(row, field);
            if (!rows.TryAdd(id, row))
                throw new FormatException($"{table}: duplicate row ID {id}");
        }
        result.Add(table, rows);
    }

    foreach (var table in new[] { "tournaments", "matches", "season_players", "tournament_decks" })
    {
        if (result[table].Count == 0)
            throw new FormatException($"{table}: insufficient data for a result comparison");
    }
    return result;
}

static Dictionary<string, JsonElement> ReadObject(JsonElement element) =>
    element.EnumerateObject().ToDictionary(property => Normalize(property.Name),
        property => property.Value, StringComparer.OrdinalIgnoreCase);

static JsonElement Require(Dictionary<string, JsonElement> row, string field) =>
    row.TryGetValue(Normalize(field), out var value)
        ? value
        : throw new FormatException($"Missing field: {field}");

static string Normalize(string name) => name.Replace("_", "");
