using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.History;

public record GetPlayerStatisticsQuery(string AccessCode, string ChipId) : IRequest<PlayerStatistics>;

public class GetPlayerStatisticsQueryHandler(ServerDbContext context)
    : IRequestHandler<GetPlayerStatisticsQuery, PlayerStatistics>
{
    public async Task<PlayerStatistics> Handle(GetPlayerStatisticsQuery request, CancellationToken cancellationToken)
    {
        var cardId = await context.CardProfiles
            .Where(c => c.AccessCode == request.AccessCode && c.ChipId == request.ChipId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidCardDataException("Card Profile is invalid");

        var record = await context.WinLossRecordDbSet.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId, cancellationToken);
        var player = await context.PlayerBattleStatisticDbSet.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId, cancellationToken);
        var groups = await LoadHistoryGroups(cardId, cancellationToken);
        var today = groups.Where(g => g.Today).ToList();

        ModeResults Mode(string mode, uint? wins, uint? losses) => new(mode,
            wins.HasValue ? MatchTotals.FromWinsAndLosses(wins.Value, losses.GetValueOrDefault())
                          : Summarize(groups.Where(g => g.Mode == mode)),
            Summarize(today.Where(g => g.Mode == mode)));

        var modes = new List<ModeResults>
        {
            Mode(BattleModeConstant.OfflineSolo, record?.ShuffleWin, record?.ShuffleLose),
            Mode(BattleModeConstant.OfflineTeam, record?.TeamWin, record?.TeamLose),
            Mode(BattleModeConstant.ClassMatchSolo, record?.ClassSoloWin, record?.ClassSoloLose),
            Mode(BattleModeConstant.ClassMatchTeam, record?.ClassTeamWin, record?.ClassTeamLose)
        };
        var total = record is null ? Summarize(groups) : MatchTotals.FromWinsAndLosses(record.TotalWin, record.TotalLose);
        var overall = Performance(groups, player?.TotalGivenDamage, player?.TotalEnemyDefeatedCount,
            player?.TotalExBurstDamage, player?.TotalNoDamageBattleCount);

        var bursts = ByBurst(groups);
        var counters = await context.PlayerBurstStatisticsDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId && x.TotalBattle > 0).ToListAsync(cancellationToken);
        foreach (var counter in counters)
            bursts[counter.BurstType] = new MatchTotals(counter.TotalBattle, counter.TotalWin);

        var suits = await LoadSuits(cardId, groups, cancellationToken);
        return new PlayerStatistics(total, Summarize(today), modes, overall,
            player?.TotalClassMatchTenConsecutiveWinCount ?? 0, bursts, suits);
    }

    // Aggregate before materializing. The recent history endpoint only returns the latest 100 rounds.
    private Task<List<HistoryGroup>> LoadHistoryGroups(int cardId, CancellationToken cancellationToken)
    {
        var day = DateTime.Today;
        var start = new DateTimeOffset(day).ToUnixTimeSeconds();
        var end = new DateTimeOffset(day.AddDays(1)).ToUnixTimeSeconds();
        return context.BattleHistoryDbSet.Where(h => h.CardId == cardId)
            .GroupBy(h => new
            {
                h.BattleSelf.MobileSuitId, h.BattleMode, h.BurstType,
                Today = (long)h.PlayedAt >= start && (long)h.PlayedAt < end
            })
            .Select(g => new HistoryGroup(
                g.Key.MobileSuitId, g.Key.BattleMode, g.Key.BurstType, g.Key.Today,
                g.Count(), g.Count(h => h.IsWin), g.Max(h => (long)h.PlayedAt),
                g.Sum(h => (long)h.GivenDamage), g.Sum(h => (long)h.TakenDamage),
                g.Sum(h => (long)h.Score), g.Sum(h => (long)h.OverheatCount),
                g.Sum(h => (long)h.BurstCount), g.Sum(h => (long)h.TotalExBurstDamage),
                g.Count(h => h.TakenDamage == 0)))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<SuitStatistics>> LoadSuits(int cardId, List<HistoryGroup> groups, CancellationToken token)
    {
        var history = groups.ToLookup(g => g.MobileSuitId);
        var mastery = await context.MobileSuitUsageDbSet
            .Where(x => x.CardId == cardId && x.MsUsedNum > 0)
            .GroupBy(x => x.MstMobileSuitId)
            .Select(g => new { Id = g.Key, Points = g.Max(x => x.MsUsedNum) })
            .ToDictionaryAsync(x => x.Id, x => x.Points, token);
        var stats = await context.MobileSuitPvPStatisticDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId && x.TotalBattleCount > 0)
            .ToDictionaryAsync(x => x.MstMobileSuitId, token);
        var ranks = await LoadServerRanks(cardId, token);
        var suits = new List<SuitStatistics>();
        foreach (var id in stats.Keys.Union(mastery.Keys).Union(history.Select(g => g.Key)))
        {
            var rows = history[id].ToList();
            var stat = stats.GetValueOrDefault(id);
            var results = stat is null ? Summarize(rows)
                : new MatchTotals(stat.TotalBattleCount, Math.Min(stat.TotalWinCount, stat.TotalBattleCount));
            var performance = Performance(rows, stat?.TotalGivenDamage, stat?.TotalEnemyDefeatedCount,
                stat?.TotalExBurstDamage, stat?.TotalNoDamageBattleCount);
            suits.Add(new SuitStatistics(id, mastery.GetValueOrDefault(id), results, performance,
                rows.Count == 0 ? 0 : rows.Max(g => g.LastPlayedAt), ByBurst(rows), ranks.GetValueOrDefault(id)));
        }

        return suits.OrderByDescending(s => s.Results.Battles).ThenByDescending(s => s.Results.Wins)
            .ThenBy(s => s.MobileSuitId).ToList();
    }

    private async Task<Dictionary<uint, SuitRanks>> LoadServerRanks(int cardId, CancellationToken token)
    {
        // Compare only players of the same suit. Equal results share a rank.
        var scores = context.MobileSuitPvPStatisticDbSet.Where(s => s.TotalBattleCount > 0)
            .Select(s => new
            {
                s.CardId, s.MstMobileSuitId, Battles = s.TotalBattleCount, Wins = s.TotalWinCount,
                WinRate = (double)s.TotalWinCount / s.TotalBattleCount,
                Total = (long)s.CardProfile.WinLossRecord.TotalWin + s.CardProfile.WinLossRecord.TotalLose
            });
        var ranks = from own in scores.Where(s => s.CardId == cardId)
                    join peer in scores on own.MstMobileSuitId equals peer.MstMobileSuitId
                    group new { own, peer } by own.MstMobileSuitId into g
                    select new
                    {
                        Id = g.Key,
                        Battles = 1 + g.Count(x => x.peer.Battles > x.own.Battles),
                        Wins = 1 + g.Count(x => x.peer.Wins > x.own.Wins),
                        WinRate = 1 + g.Count(x => x.peer.WinRate > x.own.WinRate),
                        Usage = 1 + g.Count(x => x.peer.Total > 0 && x.own.Total > 0 &&
                            (double)x.peer.Battles / x.peer.Total > (double)x.own.Battles / x.own.Total)
                    };
        return await ranks.ToDictionaryAsync(r => r.Id, r => new SuitRanks(r.Battles, r.Wins, r.WinRate, r.Usage), token);
    }

    private static Dictionary<uint, MatchTotals> ByBurst(IEnumerable<HistoryGroup> rows) =>
        rows.GroupBy(g => g.BurstType).ToDictionary(g => g.Key, g => Summarize(g));

    private static MatchTotals Summarize(IEnumerable<HistoryGroup> rows) =>
        rows.Aggregate(new MatchTotals(), (total, g) => total + new MatchTotals(g.Battles, g.Wins));

    private static BattlePerformance Performance(List<HistoryGroup> rows, uint? given, uint? kills,
        uint? burstDamage, uint? noDamage) => new(
            given ?? rows.Sum(g => g.Given), rows.Sum(g => g.Taken), kills ?? 0,
            rows.Sum(g => g.Score), rows.Sum(g => g.Overheats), rows.Sum(g => g.Bursts),
            burstDamage ?? rows.Sum(g => g.BurstDamage), noDamage ?? rows.Sum(g => (long)g.NoDamage),
            rows.Sum(g => (long)g.Battles));

    private record HistoryGroup(uint MobileSuitId, string Mode, uint BurstType, bool Today,
        int Battles, int Wins, long LastPlayedAt, long Given, long Taken, long Score,
        long Overheats, long Bursts, long BurstDamage, int NoDamage);
}
