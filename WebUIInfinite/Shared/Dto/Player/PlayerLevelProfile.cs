namespace WebUIInfinite.Shared.Dto.Player;

public class PlayerLevelProfile
{
    public const uint MaxBadgeId = 53;
    public const uint MinEditableLevel = 1;
    public const uint MaxEditableLevel = 1000;

    // Retained for older API clients; current server always returns zero/false.
    public uint RoundLevel { get; set; } = 0;
    public uint PlayerLevel { get; set; } = 0;
    public uint BadgeId { get; set; }
    public uint CurrentExp { get; set; } = 0;
    public bool AbleToStepUpRound { get; set; } = false;
    public ExpRequirement ExpRequirement { get; set; } = new();
}
