using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace DmLeagueManager.Models;

[Table("banned_cards")]
public class BannedCard : BaseModel
{
    [PrimaryKey("id")]
    public int Id { get; set; }

    [Column("season_id")]
    public int SeasonId { get; set; }

    [Column("card_name")]
    public string CardName { get; set; } = "";

    public const string AddedCategory = "added";

    public static IReadOnlyDictionary<string, string> Categories { get; } = new Dictionary<string, string>
    {
        [AddedCategory] = "追加殿堂枠",
        ["released"] = "殿堂解除枠",
        ["ban_released"] = "禁止解除枠",
        ["banned"] = "禁止殿堂枠"
    };

    [Column("category")]
    public string Category { get; set; } = AddedCategory;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}
