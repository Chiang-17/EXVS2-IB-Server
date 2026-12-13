using WebUIInfinite.Shared.Dto.Common;

namespace WebUIInfinite.Shared.Dto.Request;

public class UpdateReplaySettingsRequest : BasicCardRequest
{
    public ReplaySettings? Settings { get; set; }
}
