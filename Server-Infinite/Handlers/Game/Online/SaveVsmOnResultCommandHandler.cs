using nue.protocol.exvs;
using ServerInfinite.Persistence;
using MediatR;
using ServerInfinite.Commands.SaveBattle.Common;

namespace ServerInfinite.Handlers.Game.Online;

public record SaveVsmOnResultCommand(Request Request) : IRequest<Response>;

public class SaveVsmOnResultCommandHandler(ServerDbContext context, ILogger<SaveVsmOnResultCommandHandler> logger)
    : IRequestHandler<SaveVsmOnResultCommand, Response>
{
    public Task<Response> Handle(SaveVsmOnResultCommand request, CancellationToken cancellationToken)
    {
        Request.SaveVsmOnResult save = request.Request.save_vsm_on_result;
        if (save?.Result is { ObtainedBadgePoint: not 0 } result && !string.IsNullOrEmpty(save.SessionId))
        {
            var cardProfile = context.CardProfiles.FirstOrDefault(x => x.SessionId == save.SessionId && x.Id == save.PilotId);
            if (cardProfile != null)
            {
                new SaveBadgeCommand(context, logger).Save(cardProfile, result.ObtainedBadgePoint);
                context.SaveChanges();
            }
        }
        return Task.FromResult(new Response
        {
            Type = request.Request.Type,
            RequestId = request.Request.RequestId,
            Error = Error.Success,
            save_vsm_on_result = new Response.SaveVsmOnResult()
        });
    }
}
