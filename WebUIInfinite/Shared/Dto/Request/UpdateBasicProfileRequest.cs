using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Shared.Dto.Request;

public class UpdateBasicProfileRequest : BasicCardRequest
{
    public BasicProfile BasicProfile { get; set; } = new();
    public uint? BadgeId { get; set; }
    public uint? PlayerLevelId { get; set; }
}
