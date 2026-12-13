using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using nue.protocol.exvs;
using ServerInfinite.Models.Config;
using ServerInfinite.Persistence;

namespace ServerInfinite.Handlers.Game;

public record LoadReplayCardQuery(Request Request) : IRequest<Response>;

/// <summary>
/// MTHD_LOAD_REPLAY_CARD：回放画面打开时，把「玩家设置 → 回放设置」下发给机台
/// （Response.LoadReplayCard.user.replay_config）。
/// </summary>
public class LoadReplayCardQueryHandler : IRequestHandler<LoadReplayCardQuery, Response>
{
    private readonly ServerDbContext _context;

    private readonly CardServerConfig _config;

    public LoadReplayCardQueryHandler(ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _context = context;
        _config = options.Value;
    }

    public Task<Response> Handle(LoadReplayCardQuery query, CancellationToken cancellationToken)
    {
        var request = query.Request;
        var replayRequest = request.load_replay_card;

        var response = new Response
        {
            Type = request.Type,
            RequestId = request.RequestId,
            Error = Error.Success,
            load_replay_card = new Response.LoadReplayCard
            {
                AcidError = AcidError.AcidSuccess
            }
        };

        if (replayRequest is null || string.IsNullOrEmpty(replayRequest.AccessCode))
        {
            return Task.FromResult(response);
        }

        var card = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == replayRequest.AccessCode && x.ChipId == replayRequest.ChipId);

        if (card is null)
        {
            return Task.FromResult(response);
        }

        var config = _context.ReplayConfigDbSet.AsNoTracking()
            .FirstOrDefault(x => x.CardId == card.Id);

        response.load_replay_card.PilotId = (uint) card.Id;
        response.load_replay_card.IsNewCard = card.IsNewCard;
        response.load_replay_card.User = new Response.LoadReplayCard.MobileUserGroup
        {
            UserId = (uint) card.Id,
            Paid = false,
            TicketNum = 0,
            SlotNum = _config.MaxReplaySaveSlotPerPlayer,
            replay_config = new Response.LoadReplayCard.MobileUserGroup.ReplayConfig
            {
                View1 = config?.View1 ?? 0,
                View2Player = config?.View2Player ?? 0,
                View2Team = config?.View2Team ?? 0,
                Timeline = (config?.Timeline ?? 1) != 0,
                HideName = (config?.HideName ?? 0) != 0
            }
        };

        return Task.FromResult(response);
    }
}
