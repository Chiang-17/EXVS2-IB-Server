using MediatR;
using ServerInfinite.Mapper.Card.History;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle.History;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.History;

public record GetRecentBattleHistoriesCommand(string AccessCode, string ChipId, string? Date = null) : IRequest<List<BattleHistorySummary>>;

public class GetRecentBattleHistoriesCommandHandler : IRequestHandler<GetRecentBattleHistoriesCommand, List<BattleHistorySummary>>
{
    private readonly ServerDbContext _context;
    
    public GetRecentBattleHistoriesCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<BattleHistorySummary>> Handle(GetRecentBattleHistoriesCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        // 指定日期时返回该日全部对局（用于对战记录详情页），否则只取最近 100 场。
        var day = ParseDay(request.Date);

        var battleHistories = _context.BattleHistoryDbSet
            .Where(x => x.CardId == cardProfile.Id)
            .OrderByDescending(x => (long) x.PlayedAt)
            .ToList();

        if (day is not null)
        {
            long start = new DateTimeOffset(day.Value.Date).ToUnixTimeSeconds();
            long end = new DateTimeOffset(day.Value.Date.AddDays(1)).ToUnixTimeSeconds();

            battleHistories = battleHistories
                .Where(x => (long) x.PlayedAt >= start && (long) x.PlayedAt < end)
                .ToList();
        }
        else
        {
            battleHistories = battleHistories.Take(100).ToList();
        }

        var battleHistorySummaries = battleHistories
            .Select(battleHistory =>
            {
                var actionItems = _context.BattleActionLogsDbSet
                    .Where(x => x.BattleHistoryId == battleHistory.Id)
                    .OrderBy(x => x.FrameTime)
                    .Select(x => x.ToBattleHistoryActionItem())
                    .ToList();
                
                var battleHistorySummary = new BattleHistorySummary()
                {
                    BattleHistoryId = battleHistory.Id,
                    BattleMode = battleHistory.BattleMode,
                    PlayedAt = battleHistory.PlayedAt,
                    IsWin = battleHistory.IsWin,
                    ElapsedSeconds = battleHistory.ElapsedSeconds,
                    StageId = battleHistory.StageId,
                    Score = battleHistory.Score,
                    BurstType = battleHistory.BurstType,
                    SelfPlayer = CreateSelfPlayer(battleHistory, cardProfile),
                    Teammate = CreateTeammate(battleHistory),
                    Opponents = CreateOpponents(battleHistory),
                    ActionItems = actionItems,
                    MiscStats = battleHistory.ToMiscStats(),
                    DamageStats = battleHistory.ToDamageStats(),
                    BurstStats = battleHistory.ToBurstStats(),
                };

                return battleHistorySummary;
            })
            .ToList();
        
        return Task.FromResult(battleHistorySummaries);
    }

    private static DateTime? ParseDay(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
        {
            return null;
        }

        return DateTime.TryParse(date, out var parsed) ? parsed.Date : null;
    }

    private BattleHistoryPlayer CreateSelfPlayer(BattleHistory battleHistory, CardProfile cardProfile)
    {
        var selfPlayerRecord = _context.BattleSelfDbSet
            .First(x => x.BattleHistoryId == battleHistory.Id && x.CardId == cardProfile.Id);

        var selfPlayer = selfPlayerRecord.ToBattleHistoryPlayer();
        selfPlayer.ConsecutiveWinCount = battleHistory.ConsecutiveWinCount;
        selfPlayer.BurstType = battleHistory.BurstType;
        selfPlayer.HasCard = true;
        
        var mobileSuit = _context.MobileSuitUsageDbSet
            .FirstOrDefault(x => x.MstMobileSuitId == selfPlayer.MobileSuitId);

        if (mobileSuit is not null)
        {
            selfPlayer.CostumeId = mobileSuit.CostumeId;
        }
        
        return selfPlayer;
    }

    private BattleHistoryPlayer? CreateTeammate(BattleHistory battleHistory)
    {
        var teammate = _context.BattleAllyDbSet
            .FirstOrDefault(x => x.BattleHistoryId == battleHistory.Id);

        if (teammate is null)
        {
            return null;
        }
        
        var teammatePlayer = teammate.ToBattleHistoryPlayer();
        teammatePlayer.HasCard = teammatePlayer.CardId > 0
                                 && _context.CardProfiles.Any(x => x.Id == teammatePlayer.CardId);

        if (!teammatePlayer.HasCard)
        {

            teammatePlayer.ConsecutiveWinCount = 0;
            return teammatePlayer;
        }

        teammatePlayer.HasCard = true;
        var teammateBattleHistory = _context.BattleHistoryDbSet
            .FirstOrDefault(x => x.CardId == teammate.CardId && (long) x.PlayedAt == (long) battleHistory.PlayedAt);
        
        if (teammateBattleHistory is not null)
        {
            teammatePlayer.ConsecutiveWinCount = teammateBattleHistory.ConsecutiveWinCount;
            teammatePlayer.BurstType = teammateBattleHistory.BurstType;
        }
        else
        {
            teammatePlayer.ConsecutiveWinCount = 0;
        }
        
        var mobileSuit = _context.MobileSuitUsageDbSet
            .FirstOrDefault(x => x.MstMobileSuitId == teammatePlayer.MobileSuitId);

        if (mobileSuit is not null)
        {
            teammatePlayer.CostumeId = mobileSuit.CostumeId;
        }
        
        return teammatePlayer;
    }
    
    private List<BattleHistoryPlayer> CreateOpponents(BattleHistory battleHistory)
    {
        var opponents = _context.BattleTargetDbSet
            .Where(x => x.BattleHistoryId == battleHistory.Id)
            .OrderBy(x => x.Id)
            .ToList();

        return opponents.Select(opponent =>
            {
                var opponentPlayer = opponent.ToBattleHistoryPlayer();
                opponentPlayer.HasCard = opponentPlayer.CardId > 0
                                         && _context.CardProfiles.Any(x => x.Id == opponentPlayer.CardId);

                if (!opponentPlayer.HasCard)
                {

                    opponentPlayer.ConsecutiveWinCount = 0;
                    return opponentPlayer;
                }

                opponentPlayer.HasCard = true;

                var opponentBattleHistory = _context.BattleHistoryDbSet
                    .FirstOrDefault(x => x.CardId == opponent.CardId && (long) x.PlayedAt == (long) battleHistory.PlayedAt);

                if (opponentBattleHistory is not null)
                {
                    opponentPlayer.ConsecutiveWinCount = opponentBattleHistory.ConsecutiveWinCount;
                    opponentPlayer.BurstType = opponentBattleHistory.BurstType;
                }
                else
                {
                    opponentPlayer.ConsecutiveWinCount = 0;
                }
                
                var mobileSuit = _context.MobileSuitUsageDbSet
                    .FirstOrDefault(x => x.MstMobileSuitId == opponentPlayer.MobileSuitId);

                if (mobileSuit is not null)
                {
                    opponentPlayer.CostumeId = mobileSuit.CostumeId;
                }

                return opponentPlayer;
            })
            .ToList();
    }
}