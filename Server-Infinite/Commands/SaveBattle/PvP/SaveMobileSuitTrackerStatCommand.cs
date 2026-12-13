using ServerInfinite.Context.Battle;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.MobileSuit;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;

namespace ServerInfinite.Commands.SaveBattle.PvP;

public class SaveMobileSuitTrackerStatCommand : ISaveBattleDataCommand
{
    private readonly ServerDbContext _context;

    public SaveMobileSuitTrackerStatCommand(ServerDbContext context)
    {
        _context = context;
    }

    public void Save(CardProfile cardProfile, BattleResultContext battleResultContext)
    {
        var suits = battleResultContext.MobileSuitMasteryDomain;
        Record(cardProfile, battleResultContext, suits.ActualMobileSuitId);
        if (suits.RandomMobileSuitId is uint randomId)
            Record(cardProfile, battleResultContext, randomId);
    }

    private void Record(CardProfile cardProfile, BattleResultContext battleResultContext, uint mobileSuitId)
    {
        var commonDomain = battleResultContext.CommonDomain;
        var battleStatisticDomain = battleResultContext.BattleStatisticDomain;
        var isWin = commonDomain.IsWin;
        var tenConsecutiveWinCount = battleStatisticDomain.ConsecutiveWinCount == 10 ? 1u : 0u;

        var mobileSuitPvPStatistic = _context.MobileSuitPvPStatisticDbSet
            .FirstOrDefault(x => x.CardId == cardProfile.Id && x.MstMobileSuitId == mobileSuitId);

        if (mobileSuitPvPStatistic is null)
        {
            mobileSuitPvPStatistic = new MobileSuitPvPStatistic
            {
                CardProfile = cardProfile,
                MstMobileSuitId = mobileSuitId
            };
            _context.Add(mobileSuitPvPStatistic);
        }

        mobileSuitPvPStatistic.TotalBattleCount += 1;
        mobileSuitPvPStatistic.TotalWinCount += isWin ? 1u : 0u;
        mobileSuitPvPStatistic.TotalGivenDamage += battleStatisticDomain.TotalGivenDamage;
        mobileSuitPvPStatistic.TotalEnemyDefeatedCount += battleStatisticDomain.TotalEnemyDefeatedCount;
        mobileSuitPvPStatistic.TotalNoDamageBattleCount += battleStatisticDomain.NoDamageFlag ? 1u : 0u;
        mobileSuitPvPStatistic.TotalExBurstDamage += battleStatisticDomain.TotalExBurstDamage;
        
        if (commonDomain.BattleMode == BattleModeConstant.ClassMatchSolo 
            || commonDomain.BattleMode == BattleModeConstant.ClassMatchTeam)
        {
            mobileSuitPvPStatistic.TotalClassMatchTenConsecutiveWinCount += tenConsecutiveWinCount;
        }
    }
}