namespace WebUIInfinite.Shared.Dto.Common;

public enum ReplayViewMode
{
    MatchCardPlayer = -1,
    Player = 0,
    Team = 1,
    Play = 2,
    Dynamic = 3
}

public class ReplaySettings
{
    public ReplayViewMode ViewMode { get; set; } = ReplayViewMode.MatchCardPlayer;
    public uint PlayerSlot { get; set; }
    public uint TeamSlot { get; set; }
    public bool Timeline { get; set; }
    public bool HideName { get; set; }
    public uint[] BgmIds { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsValid => System.Enum.IsDefined(ViewMode) && PlayerSlot <= 3 && TeamSlot <= 1 && BgmIds is not null;
}
