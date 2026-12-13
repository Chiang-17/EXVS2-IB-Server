using WebUIInfinite.Shared.Dto.Enum;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Dto.Response;

namespace WebUIInfinite.Client.Context.ViewCard;

/// <summary>战绩页的统计范围。</summary>
public enum BattleRecordScope
{
    /// <summary>全部对战模式。</summary>
    Overall,

    /// <summary>排位（クラスマッチ）。</summary>
    ClassMatch,

    /// <summary>店内对战。</summary>
    Offline
}

/// <summary>
/// 一行「X 战 / X 胜 / X%」。
/// </summary>
public sealed class BattleRecordLine
{
    public uint Battle { get; init; }

    public uint Win { get; init; }

    public double WinRate => Battle == 0 ? 0 : Math.Round(100d * Win / Battle, 2);

    public static BattleRecordLine From(BattleModeRecord? record) => new()
    {
        Battle = record?.BattleCount ?? 0,
        Win = record?.WinCount ?? 0
    };

    public static BattleRecordLine Combine(params BattleModeRecord?[] records) => new()
    {
        Battle = records.Aggregate(0u, (total, record) => total + (record?.BattleCount ?? 0)),
        Win = records.Aggregate(0u, (total, record) => total + (record?.WinCount ?? 0))
    };
}

/// <summary>
/// 战绩页单个统计范围所需的展示数据。
/// 胜负与时间区间来自服务端聚合（精确），COST / 觉醒分布来自最近对战记录（近似）。
/// </summary>
public sealed class BattleRecordStats
{
    public BattleRecordLine Total { get; set; } = new();

    public BattleRecordLine Solo { get; set; } = new();

    public BattleRecordLine Team { get; set; } = new();

    /// <summary>近 24 小时（服务端按对战时间聚合，与赛季无关）。</summary>
    public BattleRecordLine Today { get; set; } = new();

    /// <summary>近 7 天。</summary>
    public BattleRecordLine Week { get; set; } = new();

    /// <summary>近 30 天。</summary>
    public BattleRecordLine Month { get; set; } = new();

    /// <summary>1500 / 2000 / 2500 / 3000 的使用占比（0~100）。</summary>
    public double[] CostUsage { get; set; } = new double[4];

    /// <summary>Extend / Fighting / Shooting 的选择占比（0~100）。</summary>
    public double[] BurstUsage { get; set; } = new double[3];

    /// <summary>单人 / 队伍 的对局占比（0~100）。</summary>
    public double[] SoloTeamUsage { get; set; } = new double[2];

    /// <summary>击破敌机数（敵撃破数）。</summary>
    public uint EnemyDefeated { get; set; }

    /// <summary>被击破数。服务端暂无累计字段，暂为 0。</summary>
    public uint EnemyLost { get; set; }

    /// <summary>无伤场数（ノーダメージバトル）。</summary>
    public uint NoDamageBattle { get; set; }

    /// <summary>全机体击破场数。服务端暂无累计字段，暂为 0。</summary>
    public uint AllDestroyBattle { get; set; }

    /// <summary>完胜场数。服务端暂无累计字段，暂为 0。</summary>
    public uint PerfectBattle { get; set; }

    /// <summary>十连胜达成次数（10連勝達成回数）。</summary>
    public uint TenConsecutiveWin { get; set; }

    /// <summary>存在服务端尚未提供的明细字段（被击破数 / 全机体击破 / 完胜）。</summary>
    public bool DetailPartial { get; set; } = true;

    /// <summary>COST / 觉醒分布取自最近对战记录（最多 100 场），不是全量。</summary>
    public bool DistributionApproximate { get; set; }
}

/// <summary>
/// 由对战汇总、时间窗口汇总与最近对战记录拼出各页面的展示数据。
/// </summary>
public static class BattleRecordStatsFactory
{
    /// <summary>与 <c>images/common/cost/*.webp</c> 对应的 COST 档位。</summary>
    public static readonly uint[] CostBuckets = [1500, 2000, 2500, 3000];

    public static BattleRecordStats Build(
        CardBattleSummary? summary,
        IReadOnlyList<BattleHistorySummary>? histories,
        BattleRecordScope scope,
        Func<uint, uint>? costResolver = null,
        CardBattlePeriodSummary? periods = null)
    {
        summary ??= new CardBattleSummary();
        histories ??= Array.Empty<BattleHistorySummary>();

        var scopedHistories = histories.Where(history => MatchesScope(history, scope)).ToList();
        var windows = ResolveWindows(periods, scope);

        var stats = new BattleRecordStats
        {
            Total = ResolveTotal(summary, scope),
            Solo = ResolveSolo(summary, scope),
            Team = ResolveTeam(summary, scope),
            Today = BattleRecordLine.From(windows?.Today),
            Week = BattleRecordLine.From(windows?.Week),
            Month = BattleRecordLine.From(windows?.Month)
        };

        stats.CostUsage = ResolveCostUsage(summary, scopedHistories, scope, costResolver);
        stats.BurstUsage = ResolveBurstUsage(summary, scopedHistories, scope);
        stats.SoloTeamUsage = BuildRatio([stats.Solo.Battle, stats.Team.Battle]);

        // COST / 觉醒分布只能按最近对战记录推算，记录数不足以覆盖总战绩时需要标注。
        stats.DistributionApproximate = scopedHistories.Count < stats.Total.Battle;

        ResolveDetails(summary, scopedHistories, scope, stats);

        return stats;
    }

    /// <summary>按机体 Id 过滤出该机体参与过的对战记录（新的在前）。</summary>
    public static List<BattleHistorySummary> FilterByMobileSuit(
        IEnumerable<BattleHistorySummary> histories,
        uint mobileSuitId)
    {
        return histories
            .Where(history => history.SelfPlayer?.MobileSuitId == mobileSuitId)
            .OrderByDescending(history => history.PlayedAt)
            .ToList();
    }

    /// <summary>
    /// 单台机体的展示数据：累计战绩、滚动窗口、觉醒分布、单人/队伍分布全部来自服务端聚合。
    /// COST 分布对单机体来说是固定的（100% 落在它自己的 COST 档位）。
    /// </summary>
    public static BattleRecordStats BuildForMobileSuit(
        MobileSuitBattleRecord? record,
        MobileSuitBattleStatsDto? suitStats,
        uint cost = 0)
    {
        record ??= new MobileSuitBattleRecord();

        var stats = new BattleRecordStats
        {
            Total = new BattleRecordLine
            {
                Battle = suitStats?.BattleCount ?? record.BattleCount,
                Win = suitStats?.WinCount ?? record.WinCount
            },
            Solo = new BattleRecordLine
            {
                Battle = suitStats?.SoloBattleCount ?? 0,
                Win = suitStats?.SoloWinCount ?? 0
            },
            Team = new BattleRecordLine
            {
                Battle = suitStats?.TeamBattleCount ?? 0,
                Win = suitStats?.TeamWinCount ?? 0
            },
            Today = BattleRecordLine.From(suitStats?.Windows.Today),
            Week = BattleRecordLine.From(suitStats?.Windows.Week),
            Month = BattleRecordLine.From(suitStats?.Windows.Month),
            EnemyDefeated = record.EnemyDefeatedCount,
            NoDamageBattle = record.NoDamageBattleCount,
            TenConsecutiveWin = record.TenConsecutiveWinCount,
            DistributionApproximate = false
        };

        stats.BurstUsage = BuildRatio(
        [
            suitStats?.ExtendBattleCount ?? 0,
            suitStats?.FightingBattleCount ?? 0,
            suitStats?.ShootingBattleCount ?? 0
        ]);

        stats.SoloTeamUsage = BuildRatio([stats.Solo.Battle, stats.Team.Battle]);

        var costUsage = new double[CostBuckets.Length];
        var costIndex = CostBucketIndex(cost);
        if (costIndex >= 0)
        {
            costUsage[costIndex] = 100;
        }

        stats.CostUsage = costUsage;

        return stats;
    }

    private static BattlePeriodWindows? ResolveWindows(CardBattlePeriodSummary? periods, BattleRecordScope scope)
    {
        if (periods is null)
        {
            return null;
        }

        return scope switch
        {
            BattleRecordScope.ClassMatch => periods.ClassMatch,
            BattleRecordScope.Offline => periods.Offline,
            _ => periods.Overall
        };
    }

    private static bool MatchesScope(BattleHistorySummary history, BattleRecordScope scope)
    {
        var mode = history.BattleMode ?? string.Empty;

        return scope switch
        {
            BattleRecordScope.ClassMatch => mode.StartsWith("ClassMatch", StringComparison.OrdinalIgnoreCase),
            BattleRecordScope.Offline => mode.StartsWith("Offline", StringComparison.OrdinalIgnoreCase),
            _ => true
        };
    }

    private static BattleRecordLine ResolveTotal(CardBattleSummary summary, BattleRecordScope scope)
    {
        return scope switch
        {
            BattleRecordScope.ClassMatch => BattleRecordLine.Combine(summary.ClassMatchSolo, summary.ClassMatchTeam),
            BattleRecordScope.Offline => BattleRecordLine.Combine(summary.OfflineSolo, summary.OfflineTeam),
            _ => summary.Total.BattleCount > 0
                ? BattleRecordLine.From(summary.Total)
                : BattleRecordLine.Combine(summary.OfflineSolo, summary.OfflineTeam, summary.ClassMatchSolo,
                    summary.ClassMatchTeam, summary.Fes, summary.Free)
        };
    }

    private static BattleRecordLine ResolveSolo(CardBattleSummary summary, BattleRecordScope scope)
    {
        return scope switch
        {
            BattleRecordScope.ClassMatch => BattleRecordLine.From(summary.ClassMatchSolo),
            BattleRecordScope.Offline => BattleRecordLine.From(summary.OfflineSolo),
            _ => BattleRecordLine.Combine(summary.OfflineSolo, summary.ClassMatchSolo, summary.Free)
        };
    }

    private static BattleRecordLine ResolveTeam(CardBattleSummary summary, BattleRecordScope scope)
    {
        return scope switch
        {
            BattleRecordScope.ClassMatch => BattleRecordLine.From(summary.ClassMatchTeam),
            BattleRecordScope.Offline => BattleRecordLine.From(summary.OfflineTeam),
            _ => BattleRecordLine.Combine(summary.OfflineTeam, summary.ClassMatchTeam)
        };
    }

    private static double[] BuildRatio(IReadOnlyList<uint> values)
    {
        var total = values.Aggregate(0d, (sum, value) => sum + value);
        var result = new double[values.Count];

        if (total <= 0)
        {
            return result;
        }

        for (var i = 0; i < values.Count; i++)
        {
            result[i] = Math.Round(values[i] / total * 100d, 2);
        }

        return result;
    }

    private static double[] ResolveCostUsage(
        CardBattleSummary summary,
        IReadOnlyList<BattleHistorySummary> scopedHistories,
        BattleRecordScope scope,
        Func<uint, uint>? costResolver)
    {
        var counts = new double[CostBuckets.Length];

        // 「战绩」页用机体累计战绩，精确；排位 / 店内只能按最近对战记录推算。
        if (scope == BattleRecordScope.Overall && summary.MobileSuits.Count > 0)
        {
            foreach (var record in summary.MobileSuits)
            {
                if (record.BattleCount == 0)
                {
                    continue;
                }

                var index = CostBucketIndex(costResolver?.Invoke(record.MstMobileSuitId) ?? 0);
                if (index >= 0)
                {
                    counts[index] += record.BattleCount;
                }
            }

            return BuildRatio(counts.Select(value => (uint) value).ToArray());
        }

        foreach (var history in scopedHistories)
        {
            var index = CostBucketIndex(costResolver?.Invoke(history.SelfPlayer?.MobileSuitId ?? 0) ?? 0);
            if (index >= 0)
            {
                counts[index]++;
            }
        }

        return BuildRatio(counts.Select(value => (uint) value).ToArray());
    }

    private static int CostBucketIndex(uint cost)
    {
        for (var i = 0; i < CostBuckets.Length; i++)
        {
            if (CostBuckets[i] == cost)
            {
                return i;
            }
        }

        return -1;
    }

    private static double[] ResolveBurstUsage(
        CardBattleSummary summary,
        IReadOnlyList<BattleHistorySummary> scopedHistories,
        BattleRecordScope scope)
    {
        if (scope == BattleRecordScope.Overall && summary.Bursts.Count > 0)
        {
            var counts = new double[3];
            foreach (var burst in summary.Bursts)
            {
                var index = BurstIndex(burst.BurstType);
                if (index >= 0)
                {
                    counts[index] += burst.BattleCount;
                }
            }

            return BuildRatio(counts.Select(value => (uint) value).ToArray());
        }

        var historyCounts = new double[3];
        foreach (var history in scopedHistories)
        {
            var index = BurstIndex(history.BurstType);
            if (index >= 0)
            {
                historyCounts[index]++;
            }
        }

        return BuildRatio(historyCounts.Select(value => (uint) value).ToArray());
    }

    /// <summary>图表顺序固定为 Extend / Fighting / Shooting。</summary>
    private static int BurstIndex(uint burstType)
    {
        return burstType switch
        {
            (uint) BurstType.Extend => 0,
            (uint) BurstType.Fighting => 1,
            (uint) BurstType.Shooting => 2,
            _ => -1
        };
    }

    private static void ResolveDetails(
        CardBattleSummary summary,
        IReadOnlyList<BattleHistorySummary> scopedHistories,
        BattleRecordScope scope,
        BattleRecordStats stats)
    {
        var statistic = summary.Statistics;
        var offline = summary.OfflineStatistics ?? new BattleModeStatistics();
        var classMatch = summary.ClassMatchStatistics ?? new BattleModeStatistics();

        // 明细现在由服务端按对局历史聚合，不再是"占位 0"。
        stats.DetailPartial = false;

        switch (scope)
        {
            case BattleRecordScope.Overall:
                stats.EnemyDefeated = statistic.EnemyDefeatedCount;
                stats.NoDamageBattle = statistic.NoDamageBattleCount;
                stats.TenConsecutiveWin = statistic.TenConsecutiveWinCount;
                // 全局累计没有「被击破 / 全击破 / 完胜」，用两个模式合计补齐。
                stats.EnemyLost = offline.EnemyLost + classMatch.EnemyLost;
                stats.AllDestroyBattle = offline.AllDestroyBattle + classMatch.AllDestroyBattle;
                stats.PerfectBattle = offline.PerfectBattle + classMatch.PerfectBattle;
                break;

            case BattleRecordScope.ClassMatch:
                stats.EnemyDefeated = classMatch.EnemyDefeated;
                stats.EnemyLost = classMatch.EnemyLost;
                stats.NoDamageBattle = classMatch.NoDamageBattle;
                stats.AllDestroyBattle = classMatch.AllDestroyBattle;
                stats.PerfectBattle = classMatch.PerfectBattle;
                stats.TenConsecutiveWin = classMatch.TenConsecutiveWin;
                break;

            default:
                stats.EnemyDefeated = offline.EnemyDefeated;
                stats.EnemyLost = offline.EnemyLost;
                stats.NoDamageBattle = offline.NoDamageBattle;
                stats.AllDestroyBattle = offline.AllDestroyBattle;
                stats.PerfectBattle = offline.PerfectBattle;
                stats.TenConsecutiveWin = offline.TenConsecutiveWin;
                break;
        }
    }

    private static uint CountNoDamage(IEnumerable<BattleHistorySummary> histories)
    {
        return (uint) histories.Count(history => history.DamageStats?.TakenDamage == 0);
    }
}
