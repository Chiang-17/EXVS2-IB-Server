using MediatR;
using ServerInfinite.Persistence;
using WebUIOVer.Shared.Dto.Response;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Navi;

public record GetNaviProfileCommand(string AccessCode, string ChipId) : IRequest<NaviProfile>;

public class GetNaviProfileCommandHandler : IRequestHandler<GetNaviProfileCommand, NaviProfile>
{
    private readonly ServerDbContext _context;

    public GetNaviProfileCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<NaviProfile> Handle(GetNaviProfileCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile == null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var navis = _context.NaviDbSet
            .Where(x => x.CardProfile == cardProfile)
            .ToList();

        var naviSetting = _context.NaviSettingDbSet
            .First(x => x.CardProfile == cardProfile);

        var userNavis = navis
            .Select(navi => new WebUIInfinite.Shared.Dto.Common.Navi
            {
                Id = navi.GuestNavId,
                BattleNavSettingFlag = navi.BattleNavSettingFlag,
                CostumeId = navi.GuestNavCostume,
                Familiarity = navi.GuestNavFamiliarity
            })
            .OrderBy(navi => navi.Id)
            .ToList();

        var defaultUiNavi = navis.LastOrDefault(navi => navi.GuestNavSettingFlag);
        
        var naviProfile = new NaviProfile
        {
            DefaultUiNaviId = defaultUiNavi?.GuestNavId ?? 0,
            DefaultBattleNaviId = defaultUiNavi is { BattleNavSettingFlag: true } ? defaultUiNavi.GuestNavId : 0,
            UserNavis = userNavis,
            BattleNavAdviseFlag = naviSetting.BattleNavAdviseFlag,
            BattleNavNotifyFlag = naviSetting.BattleNavNotifyFlag
        };

        return Task.FromResult(naviProfile);
    }
}
