using DmLeagueManager.Models;
using Supabase;

namespace DmLeagueManager.Services;

public class BannedCardService(Client supabase, AppConfig config)
{
    public async Task<List<BannedCard>> GetBySeasonAsync(int seasonId)
    {
        if (config.UseMock)
        {
            await Task.Delay(100);
            return MockData.BannedCards.Where(b => b.SeasonId == seasonId).ToList();
        }

        var result = await supabase.From<BannedCard>()
            .Where(b => b.SeasonId == seasonId)
            .Order("created_at", Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        return result.Models;
    }

    public async Task<BannedCard> AddAsync(int seasonId, string cardName, string category)
    {
        if (config.UseMock)
        {
            await Task.Delay(200);
            var card = new BannedCard
            {
                Id = MockData.BannedCards.Any() ? MockData.BannedCards.Max(b => b.Id) + 1 : 1,
                SeasonId = seasonId,
                CardName = cardName,
                Category = category,
                CreatedAt = DateTime.Now
            };
            MockData.BannedCards.Add(card);
            return card;
        }

        var newCard = new BannedCard { SeasonId = seasonId, CardName = cardName, Category = category };
        var result = await supabase.From<BannedCard>().Insert(newCard);
        return result.Model!;
    }

    public async Task<int> CopyToSeasonAsync(int sourceSeasonId, int targetSeasonId)
    {
        if (!config.UseMock)
        {
            var result = await supabase.Rpc("copy_season_card_rules", new
            {
                p_source_season_id = sourceSeasonId, p_target_season_id = targetSeasonId
            });
            return System.Text.Json.JsonSerializer.Deserialize<int>(result.Content
                ?? throw new InvalidOperationException("引き継ぎ件数を取得できませんでした。"));
        }

        var source = await GetBySeasonAsync(sourceSeasonId);
        var target = await GetBySeasonAsync(targetSeasonId);
        var registered = target.Select(card => (card.CardName, card.Category)).ToHashSet();
        var additions = source
            .Where(card => registered.Add((card.CardName, card.Category)))
            .Select(card => new BannedCard
            {
                SeasonId = targetSeasonId,
                CardName = card.CardName,
                Category = card.Category
            })
            .ToList();

        if (additions.Count == 0) return 0;

        foreach (var card in additions)
            await AddAsync(card.SeasonId, card.CardName, card.Category);

        return additions.Count;
    }

    public async Task DeleteAsync(int id)
    {
        if (config.UseMock)
        {
            await Task.Delay(200);
            var card = MockData.BannedCards.FirstOrDefault(b => b.Id == id);
            if (card != null) MockData.BannedCards.Remove(card);
            return;
        }

        await supabase.From<BannedCard>()
            .Where(b => b.Id == id)
            .Delete();
    }
}
