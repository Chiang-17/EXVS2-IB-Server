using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;

namespace ServerInfinite.Commands.LoadCard.MobileUser;

/// <summary>
/// LoadCard.mobile_user_group.battle_option_1/2/3 (tag 44/45/46): VS.ルートバトル 的出撃オプション。
/// 网页侧在「玩家设置 → VS 路线战」里设置三个选项槽，刷卡时下发给机台；未启用时一律发 0。
/// </summary>
public class LoadBattleOptionCommand : ILoadCardMobileUserCommand
{
    private readonly ServerDbContext _context;

    public LoadBattleOptionCommand(ServerDbContext context)
    {
        _context = context;
    }

    public void Fill(CardProfile cardProfile, Response.LoadCard.MobileUserGroup mobileUserGroup)
    {
        var setting = _context.RouteBattleSettingDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id);

        if (setting is null || !setting.UseOptions)
        {
            mobileUserGroup.BattleOption1 = 0;
            mobileUserGroup.BattleOption2 = 0;
            mobileUserGroup.BattleOption3 = 0;
            return;
        }

        mobileUserGroup.BattleOption1 = (int) setting.BattleOption1;
        mobileUserGroup.BattleOption2 = (int) setting.BattleOption2;
        mobileUserGroup.BattleOption3 = (int) setting.BattleOption3;
    }
}
