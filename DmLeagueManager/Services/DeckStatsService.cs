using DmLeagueManager.Models;
using Supabase;

namespace DmLeagueManager.Services;

public class DeckStats
{
    public Deck Deck { get; set; } = null!;
    public int WinCount { get; set; }
    public int LoseCount { get; set; }
    public int TotalGames => WinCount + LoseCount;
    public double WinRate => TotalGames == 0 ? 0 : Math.Round((double)WinCount / TotalGames * 100, 1);
    public int FirstPlayerGames { get; set; }
    public int KnownFirstPlayerGames { get; set; }
    public double? FirstPlayerUsageRate => KnownFirstPlayerGames == 0
        ? null : 100.0 * FirstPlayerGames / KnownFirstPlayerGames;
    public double? AverageMatchIndex { get; set; }
    public List<DeckMatchRecord> WinRecords { get; set; } = new();
    public List<DeckMatchRecord> LoseRecords { get; set; } = new();
}

public class DeckMatchRecord
{
    public string OpponentDeckName { get; set; } = "";
    public string OpponentPlayerName { get; set; } = "";
    public DateTime PlayedAt { get; set; }
}

public class DeckStatsService(Client supabase, AppConfig config)
{
    public async Task<DeckStats> GetDeckStatsAsync(
        int deckId,
        List<Match> allMatches,
        Dictionary<int, Deck> deckMap,
        Dictionary<int, Player> playerMap)
    {
        var deck = deckMap.GetValueOrDefault(deckId);
        if (deck == null) return new DeckStats { Deck = new Deck { Name = "不明" } };

        var stats = new DeckStats { Deck = deck };
        long matchIndexSum = 0;
        int indexedGames = 0;

        foreach (var m in allMatches)
        {
            bool won = m.WinnerDeckId == deckId;
            if (!won && m.LostDeckId != deckId)
                continue;

            if (m.FirstPlayerId.HasValue &&
                (m.FirstPlayerId == m.WinnerPlayerId || m.FirstPlayerId == m.LoserPlayerId))
            {
                stats.KnownFirstPlayerGames++;
                if (m.FirstPlayerId == (won ? m.WinnerPlayerId : m.LoserPlayerId))
                    stats.FirstPlayerGames++;
            }

            if (m.MatchIndex is > 0)
            {
                matchIndexSum += m.MatchIndex.Value;
                indexedGames++;
            }

            if (won)
            {
                // このデッキが勝った試合
                var lostDeck = deckMap.GetValueOrDefault(m.LostDeckId);
                stats.WinCount++;
                stats.WinRecords.Add(new DeckMatchRecord
                {
                    OpponentDeckName = lostDeck?.Name ?? "不明",
                    OpponentPlayerName = playerMap.GetValueOrDefault(m.LoserPlayerId)?.Name ?? "不明",
                    PlayedAt = m.PlayedAt
                });
            }
            else
            {
                // このデッキが負けた試合
                var winnerDeck = deckMap.GetValueOrDefault(m.WinnerDeckId);
                stats.LoseCount++;
                stats.LoseRecords.Add(new DeckMatchRecord
                {
                    OpponentDeckName = winnerDeck?.Name ?? "不明",
                    OpponentPlayerName = playerMap.GetValueOrDefault(m.WinnerPlayerId)?.Name ?? "不明",
                    PlayedAt = m.PlayedAt
                });
            }
        }

        stats.AverageMatchIndex = indexedGames == 0 ? null : (double)matchIndexSum / indexedGames;
        return stats;
    }
}
