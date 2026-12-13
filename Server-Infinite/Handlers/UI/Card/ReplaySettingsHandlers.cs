using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Profile;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Card;

public record GetReplaySettingsQuery(string AccessCode, string ChipId) : IRequest<ReplaySettings>;

public class GetReplaySettingsQueryHandler(ServerDbContext context) : IRequestHandler<GetReplaySettingsQuery, ReplaySettings>
{
    public async Task<ReplaySettings> Handle(GetReplaySettingsQuery request, CancellationToken cancellationToken)
    {
        var card = await context.CardProfiles
            .Where(card => card.AccessCode == request.AccessCode && card.ChipId == request.ChipId)
            .Select(card => new { card.CustomizeProfile.ReplaySettingsJson })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidCardDataException("Card Profile is invalid");

        return CustomizeProfile.ReadReplaySettings(card.ReplaySettingsJson);
    }
}

public record UpdateReplaySettingsCommand(UpdateReplaySettingsRequest Request) : IRequest<BasicResponse>;

public class UpdateReplaySettingsCommandHandler(ServerDbContext context) : IRequestHandler<UpdateReplaySettingsCommand, BasicResponse>
{
    public async Task<BasicResponse> Handle(UpdateReplaySettingsCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var settings = request.Settings;
        if (settings is not { IsValid: true })
            throw new InvalidRequestDataException("Replay settings are invalid");

        var profile = await context.CustomizeProfileDbSet
            .FirstOrDefaultAsync(profile => profile.CardProfile.AccessCode == request.AccessCode &&
                                            profile.CardProfile.ChipId == request.ChipId, cancellationToken)
            ?? throw new InvalidCardDataException("Card Profile is invalid");

        profile.ReplaySettingsJson = JsonSerializer.Serialize(settings);
        profile.UpdateTime = DateTime.Now;
        await context.SaveChangesAsync(cancellationToken);

        return new BasicResponse { Success = true };
    }
}
