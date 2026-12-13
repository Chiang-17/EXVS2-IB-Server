using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Dtos.Request;
using ServerInfinite.Handlers.UI.Card;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/card")]
public class CardController : BaseController<CardController>
{
    private readonly IMediator _mediator;

    public CardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("getAll")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BareboneCardProfile>>> GetAll([FromQuery] GetAllBareboneCardRequest request)
    {
        var response = await _mediator.Send(new GetAllBareboneCardCommand(request));
        return response.Data.ToList();
    }
    
    [HttpGet("getBy/{accessCode}")]
    [Produces("application/json")]
    public async Task<ActionResult<BareboneCardProfile>> GetByAccessCode(String accessCode)
    {
        var response = await _mediator.Send(new GetByAccessCodeCommand(accessCode));
        return response;
    }

    [HttpGet("getBattleSummary/{accessCode}")]
    [Produces("application/json")]
    public async Task<ActionResult<CardBattleSummary>> GetBattleSummary(String accessCode)
    {
        var response = await _mediator.Send(new GetCardBattleSummaryCommand(accessCode));
        return response;
    }

    [HttpGet("getBattlePeriodSummary/{accessCode}")]
    [Produces("application/json")]
    public async Task<ActionResult<CardBattlePeriodSummary>> GetBattlePeriodSummary(String accessCode)
    {
        var response = await _mediator.Send(new GetCardBattlePeriodSummaryCommand(accessCode));
        return response;
    }

    [HttpGet("getMobileSuitBattleStats/{accessCode}/{mobileSuitId}")]
    [Produces("application/json")]
    public async Task<ActionResult<MobileSuitBattleStatsDto>> GetMobileSuitBattleStats(String accessCode, uint mobileSuitId)
    {
        var response = await _mediator.Send(new GetMobileSuitBattleStatsCommand(accessCode, mobileSuitId));
        return response;
    }

    /// <summary>机体别战绩列表，可按模式过滤（mode=classmatch / offline）。</summary>
    [HttpGet("getMobileSuitRecords/{accessCode}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<MobileSuitBattleRecord>>> GetMobileSuitRecords(String accessCode,
        [FromQuery] String? mode)
    {
        var response = await _mediator.Send(new GetMobileSuitRecordsCommand(accessCode, mode));
        return response;
    }

    [HttpPost("authorize")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> Authorize([FromBody] CardAuthorizationRequest request)
    {
        var response = await _mediator.Send(new PostCardAuthorizationCommand(request));
        return response;
    }

    [HttpGet("getBasicDisplayProfile/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicDisplayProfile>> GetBasicDisplayProfile(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetBasicDisplayProfileCommand(accessCode, chipId));
        return response;
    }
    
    [HttpPost("updateBasicProfile")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> UpdateBasicProfile([FromBody] UpdateBasicProfileRequest request)
    {
        var response = await _mediator.Send(new UpdateBasicProfileCommand(request));
        return response;
    }

    [HttpGet("getOfficialHeader/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<OfficialPlayerHeaderDto>> GetOfficialHeader(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetOfficialPlayerHeaderCommand(accessCode, chipId));
        return response;
    }
}