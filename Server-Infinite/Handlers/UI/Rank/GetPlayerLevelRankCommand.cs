using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Constants;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Player;
using WebUIInfinite.Shared.Dto.Rank;

namespace ServerInfinite.Handlers.UI.Rank;

public record GetPlayerLevelRankCommand : IRequest<PlayerLevelRankData>;

public class GetPlayerLevelRankCommandHandler
    : IRequestHandler<GetPlayerLevelRankCommand, PlayerLevelRankData>
{
    private readonly ServerDbContext _context;

    public GetPlayerLevelRankCommandHandler(ServerDbContext context)
    {
        _context = context;
    }
    
    public Task<PlayerLevelRankData> Handle(GetPlayerLevelRankCommand request, CancellationToken cancellationToken)
    {
        var rows = (
            from pl in _context.PlayerLevelDbSet.AsNoTracking()
            join cp in _context.CardProfiles.AsNoTracking() on pl.CardId equals cp.Id
            join wl in _context.WinLossRecordDbSet.AsNoTracking() on pl.CardId equals wl.CardId
            orderby pl.PlayerLevelId descending, pl.PlayerExp descending
            select new
            {
                CardId = cp.Id,
                cp.UserName,
                pl.PrestigeId,
                pl.PlayerLevelId,
                pl.BadgeId,
                pl.PlayerExp,
                wl.TotalWin,
                wl.TotalLose
            }
        ).ToList();

        var cardIds = rows.Select(r => r.CardId).Distinct().ToList();
        var favMsByCard = _context.FavouriteMobileSuitDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId) && x.MstMobileSuitId != 0)
            .OrderBy(x => x.Id)
            .Select(x => new { x.CardId, x.MstMobileSuitId })
            .ToList()
            .GroupBy(x => x.CardId)
            .ToDictionary(g => g.Key, g => g.First().MstMobileSuitId);

        var playerLevelRankDtos = new List<PlayerLevelRankDto>();
        uint currentRank = 0;
        uint? prevLevel = null;
        uint? prevExp = null;

        foreach (var row in rows)
        {
            if (prevLevel != row.PlayerLevelId || prevExp != row.PlayerExp)
            {
                currentRank++;
                prevLevel = row.PlayerLevelId;
                prevExp = row.PlayerExp;
            }

            if (currentRank > 100)
            {
                break;
            }

            favMsByCard.TryGetValue(row.CardId, out var favMsId);

            playerLevelRankDtos.Add(new PlayerLevelRankDto
            {
                Rank = currentRank,
                UserName = row.UserName,
                PrestigeId = row.PrestigeId,
                PlayerLevelId = row.PlayerLevelId,
                BadgeId = row.BadgeId,
                PlayerExp = row.PlayerExp,
                TotalWin = row.TotalWin,
                TotalLose = row.TotalLose,
                FavouriteMsId = favMsId
            });
        }

        var expRequirement = new ExpRequirement()
        {
            Round1Exp = PlayerLevelExp.Round1Exp,
            Round2Exp = PlayerLevelExp.Round2Exp,
            Round3Exp = PlayerLevelExp.Round3Exp,
            RoundExExp = PlayerLevelExp.RoundExExp
        };
        
        return Task.FromResult(new PlayerLevelRankData
        {
            PlayerLevelRanks = playerLevelRankDtos,
            ExpRequirement = expRequirement
        });
    }
}