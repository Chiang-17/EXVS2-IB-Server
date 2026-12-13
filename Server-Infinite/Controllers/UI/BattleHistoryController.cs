using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.History;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Dto.Request;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/battle-history")]
public class BattleHistoryController(IMediator mediator) : BaseController<BattleHistoryController>
{
    [HttpPost("statistics")]
    public async Task<ActionResult<PlayerStatistics>> GetStatistics(CardAuthorizationRequest request, CancellationToken cancellationToken)
    {
        return await mediator.Send(new GetPlayerStatisticsQuery(request.AccessCode, request.ChipId), cancellationToken);
    }

    [HttpGet("get-recent-battle-histories/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistorySummary>>> GetRecentBattleHistories(string accessCode, string chipId)
    {
        var response = await mediator.Send(new GetRecentBattleHistoriesCommand(accessCode, chipId));
        return response;
    }
}
