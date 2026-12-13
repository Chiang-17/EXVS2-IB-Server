using MediatR;
using Microsoft.EntityFrameworkCore;
using nue.protocol.exvs;
using ServerInfinite.Models.Cards.Profile;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Common;

namespace ServerInfinite.Handlers.Game;

public record LoadReplayCardQuery(Request Request) : IRequest<Response>;

public class LoadReplayCardQueryHandler(ServerDbContext context) : IRequestHandler<LoadReplayCardQuery, Response>
{
    public async Task<Response> Handle(LoadReplayCardQuery query, CancellationToken cancellationToken)
    {
        var request = query.Request;
        var response = new Response
        {
            Type = request.Type,
            RequestId = request.RequestId,
            Error = Error.Success
        };

        if (request.load_replay_card is not { } replayCard)
        {
            response.Error = Error.ErrRequest;
            return response;
        }

        var card = string.IsNullOrWhiteSpace(replayCard.ChipId)
            ? null
            : await context.CardProfiles
                .Where(card => card.ChipId == replayCard.ChipId)
                .OrderByDescending(card => card.AccessCode == replayCard.AccessCode)
                .ThenBy(card => card.Id)
                .Select(card => new { card.Id, card.IsNewCard, card.CustomizeProfile.ReplaySettingsJson })
                .FirstOrDefaultAsync(cancellationToken);

        var replayProfile = new Response.LoadReplayCard
        {
            AcidError = AcidError.AcidSuccess,
            IsNewCard = card?.IsNewCard ?? true,
            // The LM filters local replays by chip ID. ReplayServices is for server-hosted replays.
            User = new Response.LoadReplayCard.MobileUserGroup
            {
                UserId = (uint)(card?.Id ?? 0),
                Paid = true,
                TicketNum = 0,
                SlotNum = 0
            }
        };

        if (card is not null)
        {
            replayProfile.PilotId = (uint)card.Id;
            var settings = CustomizeProfile.ReadReplaySettings(card.ReplaySettingsJson);
            // The saved WebUI IDs are independent of LM's view1 values.
            uint? view1 = settings.ViewMode switch
            {
                ReplayViewMode.Player => 0,
                ReplayViewMode.Team => 1,
                ReplayViewMode.Dynamic => 2,
                ReplayViewMode.Play => 3,
                _ => null
            };
            if (view1 is uint lmView)
            {
                var config = new Response.LoadReplayCard.MobileUserGroup.ReplayConfig
                {
                    View1 = lmView,
                    Timeline = settings.Timeline,
                    HideName = settings.HideName,
                    BgmIds = settings.BgmIds
                };

                if (settings.ViewMode is ReplayViewMode.Player or ReplayViewMode.Dynamic)
                    config.View2Player = settings.PlayerSlot;
                if (settings.ViewMode == ReplayViewMode.Team)
                    config.View2Team = settings.TeamSlot;

                replayProfile.User.replay_config = config;
            }
        }

        response.load_replay_card = replayProfile;
        return response;
    }
}
