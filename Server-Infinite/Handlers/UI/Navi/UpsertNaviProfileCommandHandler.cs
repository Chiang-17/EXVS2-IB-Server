using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Navi;

public record UpsertNaviProfileCommand(UpsertNaviProfileRequest Request) : IRequest<BasicResponse>;

public class UpsertNaviProfileCommandHandler : IRequestHandler<UpsertNaviProfileCommand, BasicResponse>
{
    private readonly ServerDbContext _context;

    public UpsertNaviProfileCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<BasicResponse> Handle(UpsertNaviProfileCommand request, CancellationToken cancellationToken)
    {
        var upsertRequest = request.Request;
        
        var response = new BasicResponse
        {
            Success = false
        };

        var cardProfile = _context.CardProfiles
            .Include(x => x.Navis)
            .Include(x => x.NaviSetting)
            .FirstOrDefault(x => x.AccessCode == upsertRequest.AccessCode && x.ChipId == upsertRequest.ChipId);

        if (cardProfile == null)
        {
            return Task.FromResult(response);
        }

        var navis = cardProfile.Navis;
        var naviSetting = cardProfile.NaviSetting;
        naviSetting.BattleNavAdviseFlag = upsertRequest.BattleNavAdviseFlag;
        naviSetting.BattleNavNotifyFlag = upsertRequest.BattleNavNotifyFlag;

        var selectedId = upsertRequest.DefaultUiNaviId;
        var selected = selectedId == 0 ? null : navis.FirstOrDefault(n => n.GuestNavId == selectedId);
        if (selectedId != 0 && selected == null)
        {
            selected = new Models.Cards.Navi.Navi { GuestNavId = selectedId };
            navis.Add(selected);
        }

        foreach (var navi in navis)
            navi.GuestNavSettingFlag = navi == selected;

        if (selected != null && upsertRequest.DefaultBattleNaviId is uint battleId)
            selected.BattleNavSettingFlag = battleId == selectedId;

        _context.SaveChanges();

        response.Success = true;

        return Task.FromResult(response);
    }
}
