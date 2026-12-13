using System.Text.Json.Serialization;

namespace WebUIInfinite.Shared.Dto.History;

public readonly record struct MatchTotals(long Battles, long Wins)
{
    [JsonIgnore] public long Losses => Battles - Wins;
    [JsonIgnore] public double WinRate => Battles == 0 ? 0 : (double)Wins / Battles;

    public static MatchTotals FromWinsAndLosses(long wins, long losses) => new(wins + losses, wins);

    public static MatchTotals operator +(MatchTotals left, MatchTotals right) =>
        new(left.Battles + right.Battles, left.Wins + right.Wins);
}

public record ModeResults(string Mode, MatchTotals Lifetime, MatchTotals Today);

public record BattlePerformance(long GivenDamage, long TakenDamage, long Kills, long Score,
    long Overheats, long Bursts, long BurstDamage, long NoDamageBattles, long RecordedBattles);

public record SuitRanks(int Battles, int Wins, int WinRate, int Usage);

public record SuitStatistics(uint MobileSuitId, uint Mastery, MatchTotals Results, BattlePerformance Performance,
    long LastPlayedAt, Dictionary<uint, MatchTotals> ByBurst, SuitRanks? ServerRanks);

public record PlayerStatistics(MatchTotals Lifetime, MatchTotals Today, List<ModeResults> Modes,
    BattlePerformance Overall, uint RankedWinStreaks, Dictionary<uint, MatchTotals> ByBurst, List<SuitStatistics> Suits);
