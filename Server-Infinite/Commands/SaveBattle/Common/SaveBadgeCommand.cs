using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using ServerInfinite.Models.Cards.Battle;

namespace ServerInfinite.Commands.SaveBattle.Common;

/// <summary>
/// Accumulate signed badge points from battle results. Only the WebUI edits BadgeId.
/// </summary>
public class SaveBadgeCommand(ServerDbContext context, ILogger logger)
{
    private PlayerLevel? Find(CardProfile cardProfile)
    {
        int cardId = cardProfile.Id;
        var tracked = context.PlayerLevelDbSet.Local.FirstOrDefault(x => x.CardId == cardId);
        return tracked ?? context.PlayerLevelDbSet.FirstOrDefault(x => x.CardId == cardId);
    }

    public void Save(CardProfile cardProfile, int obtainedBadgePoint)
    {
        if (obtainedBadgePoint == 0)
        {
            return;
        }
        var playerLevel = Find(cardProfile);
        if (playerLevel == null)
        {
            return;
        }
        int before = playerLevel.BadgeExp;
        playerLevel.BadgeExp = checked(playerLevel.BadgeExp + obtainedBadgePoint);
        logger.LogInformation("Badge exp CardId={CardId} badge={BadgeId} exp {Before} -> {After} ({Delta:+#;-#;0})",
            cardProfile.Id, playerLevel.BadgeId, before, playerLevel.BadgeExp, obtainedBadgePoint);
    }
}
