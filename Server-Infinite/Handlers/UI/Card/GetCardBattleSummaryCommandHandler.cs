using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetCardBattleSummaryCommand(string AccessCode) : IRequest<CardBattleSummary>;

/// <summary>
/// 汇总战绩页展示用的数据。
/// 对战次数 / 胜负来自 <see cref="ServerInfinite.Models.Cards.Battle.WinLossRecord"/>，
/// 段位来自 <see cref="ServerInfinite.Models.Cards.Battle.BaseClassMatchRecord"/>，
/// 觉醒分布来自 <see cref="ServerInfinite.Models.Cards.Battle.PlayerBurstStatistics"/>，
/// 累计明细来自 <see cref="ServerInfinite.Models.Cards.Battle.PlayerBattleStatistic"/>，
/// 机体维度来自 <see cref="ServerInfinite.Models.Cards.MobileSuit.MobileSuitPvPStatistic"/>，
/// 熟练度来自 <see cref="ServerInfinite.Models.Cards.MobileSuit.MobileSuitUsage"/> 的使用回数。
/// </summary>
public class GetCardBattleSummaryCommandHandler : IRequestHandler<GetCardBattleSummaryCommand, CardBattleSummary>
{
    private readonly ServerDbContext _context;

    public GetCardBattleSummaryCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<CardBattleSummary> Handle(GetCardBattleSummaryCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefault(x => !x.IsNewCard && x.AccessCode == request.AccessCode);

        if (cardProfile is null)
        {
            // 与 GetByAccessCodeCommand 保持一致：返回 CardId = 0 的空壳，由调用方判断。
            return Task.FromResult(new CardBattleSummary());
        }

        var cardId = cardProfile.Id;

        var winLossRecord = _context.WinLossRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var soloClass = _context.SoloClassMatchRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var teamClass = _context.TeamClassMatchRecordDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var playerStatistic = _context.PlayerBattleStatisticDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);

        var burstStatistics = _context.PlayerBurstStatisticsDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToList();

        var summary = new CardBattleSummary
        {
            CardId = cardId,
            Total = ToRecord(winLossRecord?.TotalWin, winLossRecord?.TotalLose),
            OfflineSolo = ToRecord(winLossRecord?.ShuffleWin, winLossRecord?.ShuffleLose),
            OfflineTeam = ToRecord(winLossRecord?.TeamWin, winLossRecord?.TeamLose),
            ClassMatchSolo = ToRecord(winLossRecord?.ClassSoloWin, winLossRecord?.ClassSoloLose),
            ClassMatchTeam = ToRecord(winLossRecord?.ClassTeamWin, winLossRecord?.ClassTeamLose),
            Fes = ToRecord(winLossRecord?.FesWin, winLossRecord?.FesLose),
            Free = ToRecord(winLossRecord?.FreeWin, winLossRecord?.FreeLose),
            SoloClass = ToClassRecord(soloClass),
            TeamClass = ToClassRecord(teamClass),
            Bursts = burstStatistics
                .GroupBy(x => x.BurstType)
                .OrderBy(group => group.Key)
                .Select(group => new BurstBattleRecord
                {
                    BurstType = group.Key,
                    BattleCount = (uint) group.Sum(x => x.TotalBattle),
                    WinCount = (uint) group.Sum(x => x.TotalWin)
                })
                .ToList(),
            Statistics = ToPlayerStatistic(playerStatistic),
            MobileSuits = BuildMobileSuitRecords(cardId),
            OfflineStatistics = BuildModeStatistics(cardId, "Offline"),
            ClassMatchStatistics = BuildModeStatistics(cardId, "ClassMatch")
        };

        return Task.FromResult(summary);
    }

    /// <summary>
    /// 分模式累计明细：直接从对局历史 + 我方/敌方被击坠数现算，
    /// 供战绩页「詳細戦績」在 店内 / 排位 两个分区显示。
    /// </summary>
    private BattleModeStatistics BuildModeStatistics(int cardId, string modePrefix)
    {
        var battles = _context.BattleHistoryDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId && x.BattleMode.StartsWith(modePrefix))
            .Select(x => new
            {
                x.Id,
                x.IsWin,
                x.NoDamageFlag,
                x.CompleteDownFlag,
                x.PerfectWinFlag,
                x.ConsecutiveWinCount
            })
            .ToList();

        if (battles.Count == 0)
        {
            return new BattleModeStatistics();
        }

        var battleIds = battles.Select(x => x.Id).ToList();

        var selfDownNum = (uint) (_context.BattleSelfDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId && battleIds.Contains(x.BattleHistoryId))
            .Sum(x => (long?) x.DownNum) ?? 0);

        var enemyDownNum = (uint) (_context.BattleTargetDbSet
            .AsNoTracking()
            .Where(x => battleIds.Contains(x.BattleHistoryId))
            .Sum(x => (long?) x.DownNum) ?? 0);

        return new BattleModeStatistics
        {
            EnemyDefeated = enemyDownNum,
            EnemyLost = selfDownNum,
            NoDamageBattle = (uint) battles.Count(x => x.NoDamageFlag),
            AllDestroyBattle = (uint) battles.Count(x => x.CompleteDownFlag),
            PerfectBattle = (uint) battles.Count(x => x.PerfectWinFlag),
            TenConsecutiveWin = (uint) battles.Count(x =>
                x.IsWin && x.ConsecutiveWinCount > 0 && x.ConsecutiveWinCount % 10 == 0)
        };
    }

    private static BattleModeRecord ToRecord(uint? win, uint? lose)
    {
        var winCount = win ?? 0;
        var loseCount = lose ?? 0;

        return new BattleModeRecord
        {
            WinCount = winCount,
            LoseCount = loseCount,
            BattleCount = winCount + loseCount
        };
    }

    private static ClassMatchRecordInfo? ToClassRecord(Models.Cards.Battle.BaseClassMatchRecord? record)
    {
        if (record is null)
        {
            return null;
        }

        return new ClassMatchRecordInfo
        {
            ClassId = record.ClassId,
            Grade = record.Grade,
            Rate = record.Rate,
            MaxPosition = record.MaxPosition,
            ClassChangeStatus = record.ClassChangeStatus,
            WeeklyBattleCount = record.WeeklyTotalBattleCount,
            WeeklyWinCount = record.WeeklyTotalWinCount
        };
    }

    private static PlayerBattleStatisticRecord ToPlayerStatistic(
        Models.Cards.Battle.PlayerBattleStatistic? statistic)
    {
        if (statistic is null)
        {
            return new PlayerBattleStatisticRecord();
        }

        return new PlayerBattleStatisticRecord
        {
            GivenDamage = statistic.TotalGivenDamage,
            EnemyDefeatedCount = statistic.TotalEnemyDefeatedCount,
            TenConsecutiveWinCount = statistic.TotalClassMatchTenConsecutiveWinCount,
            NoDamageBattleCount = statistic.TotalNoDamageBattleCount,
            ExBurstDamage = statistic.TotalExBurstDamage
        };
    }

    private List<MobileSuitBattleRecord> BuildMobileSuitRecords(int cardId)
    {
        var pvpStatistics = _context.MobileSuitPvPStatisticDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToList();

        var masteryPoints = _context.MobileSuitUsageDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToList()
            .GroupBy(x => x.MstMobileSuitId)
            .ToDictionary(group => group.Key, group => group.Max(x => x.MsUsedNum));

        var records = pvpStatistics
            .GroupBy(statistic => statistic.MstMobileSuitId)
            .Select(group =>
            {
                var battleCount = (uint) group.Sum(statistic => statistic.TotalBattleCount);
                var winCount = (uint) group.Sum(statistic => statistic.TotalWinCount);

                return new MobileSuitBattleRecord
                {
                    MstMobileSuitId = group.Key,
                    BattleCount = battleCount,
                    WinCount = winCount,
                    // PvP 统计只保存了对战数与胜场，败场按差值补齐。
                    LoseCount = battleCount > winCount ? battleCount - winCount : 0,
                    MasteryPoint = masteryPoints.GetValueOrDefault(group.Key),
                    GivenDamage = (uint) group.Sum(statistic => statistic.TotalGivenDamage),
                    EnemyDefeatedCount = (uint) group.Sum(statistic => statistic.TotalEnemyDefeatedCount),
                    NoDamageBattleCount = (uint) group.Sum(statistic => statistic.TotalNoDamageBattleCount),
                    TenConsecutiveWinCount =
                        (uint) group.Sum(statistic => statistic.TotalClassMatchTenConsecutiveWinCount),
                    ExBurstDamage = (uint) group.Sum(statistic => statistic.TotalExBurstDamage)
                };
            })
            .ToList();

        // 只在练习 / 自由对战中使用过、尚未产生 PvP 统计的机体也要展示熟练度。
        foreach (var (mobileSuitId, masteryPoint) in masteryPoints)
        {
            if (records.Any(record => record.MstMobileSuitId == mobileSuitId))
            {
                continue;
            }

            records.Add(new MobileSuitBattleRecord
            {
                MstMobileSuitId = mobileSuitId,
                MasteryPoint = masteryPoint
            });
        }

        return records
            // 只保留真正用过的机体：有对战记录，或者至少有过使用回数。
            .Where(record => record.BattleCount > 0 || record.MasteryPoint > 0)
            .OrderByDescending(record => record.BattleCount)
            .ThenByDescending(record => record.MasteryPoint)
            .ThenBy(record => record.MstMobileSuitId)
            .ToList();
    }
}
