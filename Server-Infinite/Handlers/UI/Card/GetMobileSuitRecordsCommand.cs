using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetMobileSuitRecordsCommand(string AccessCode, string? Mode) : IRequest<List<MobileSuitBattleRecord>>;

/// <summary>
/// 机体别战绩列表，可按对战模式分组过滤（mode=classmatch / offline，或精确模式名）。
/// 与 <see cref="GetCardBattleSummaryCommandHandler"/> 的累计统计不同，这里直接按
/// <see cref="ServerInfinite.Models.Cards.Battle.History.BattleHistory"/> 的 BattleMode 现算，
/// 用于「排位机体别战绩」与「店内机体别战绩」分开显示。
/// </summary>
public class GetMobileSuitRecordsCommandHandler
    : IRequestHandler<GetMobileSuitRecordsCommand, List<MobileSuitBattleRecord>>
{
    private readonly ServerDbContext _context;

    public GetMobileSuitRecordsCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<MobileSuitBattleRecord>> Handle(GetMobileSuitRecordsCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefault(x => !x.IsNewCard && x.AccessCode == request.AccessCode);

        if (cardProfile is null)
        {
            return Task.FromResult(new List<MobileSuitBattleRecord>());
        }

        var cardId = cardProfile.Id;

        var battles = _context.BattleHistoryDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new { x.Id, x.IsWin, x.BattleMode })
            .ToList();

        if (!string.IsNullOrWhiteSpace(request.Mode) && request.Mode != "all")
        {
            battles = battles.Where(x => MatchesMode(x.BattleMode, request.Mode)).ToList();
        }

        var battleIds = battles.Select(x => x.Id).ToHashSet();
        var winIds = battles.Where(x => x.IsWin).Select(x => x.Id).ToHashSet();

        var selfRows = _context.BattleSelfDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new { x.BattleHistoryId, x.MobileSuitId })
            .ToList();

        var masteryPoints = _context.MobileSuitUsageDbSet
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToList()
            .GroupBy(x => x.MstMobileSuitId)
            .ToDictionary(group => group.Key, group => group.Max(x => x.MsUsedNum));

        var records = selfRows
            .Where(x => battleIds.Contains(x.BattleHistoryId))
            .GroupBy(x => x.MobileSuitId)
            .Select(group =>
            {
                var battleCount = (uint) group.Count();
                var winCount = (uint) group.Count(x => winIds.Contains(x.BattleHistoryId));

                return new MobileSuitBattleRecord
                {
                    MstMobileSuitId = group.Key,
                    BattleCount = battleCount,
                    WinCount = winCount,
                    LoseCount = battleCount > winCount ? battleCount - winCount : 0,
                    MasteryPoint = masteryPoints.GetValueOrDefault(group.Key)
                };
            })
            .Where(record => record.BattleCount > 0)
            .OrderByDescending(record => record.BattleCount)
            .ThenByDescending(record => record.MasteryPoint)
            .ThenBy(record => record.MstMobileSuitId)
            .ToList();

        return Task.FromResult(records);
    }

    /// <summary>分组过滤：classmatch → ClassMatch*，offline → Offline*，其余按精确模式名。</summary>
    private static bool MatchesMode(string battleMode, string mode)
    {
        if (string.IsNullOrEmpty(battleMode))
        {
            return false;
        }

        if (mode.Equals("classmatch", StringComparison.OrdinalIgnoreCase))
        {
            return battleMode.StartsWith("ClassMatch", StringComparison.OrdinalIgnoreCase);
        }

        if (mode.Equals("offline", StringComparison.OrdinalIgnoreCase))
        {
            return battleMode.StartsWith("Offline", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(battleMode, mode, StringComparison.OrdinalIgnoreCase);
    }
}
