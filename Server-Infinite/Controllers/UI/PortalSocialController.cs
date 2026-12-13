using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Portal;

namespace ServerInfinite.Controllers.UI;

/// <summary>
/// 网站侧社交接口：
/// 好友（游戏内固定搭档 TagTeam）/ 团队（战队）/ 一次性邀请码 / 站内信。鉴权沿用 accessCode + chipId。
/// </summary>
[ApiController]
[Route("ui/portal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PortalSocialController : ControllerBase
{
    private readonly PortalSocialService _social;
    private readonly IWebHostEnvironment _env;

    public PortalSocialController(PortalSocialService social, IWebHostEnvironment env)
    {
        _social = social;
        _env = env;
    }

    // ---------------------------------------------------------------- 战队

    [HttpGet("group/mine/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalGroupView>>> Mine(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalGroupView>.Fail("找不到该卡片。"));

        var group = await _social.GetMyGroup(card.Id);
        return Ok(PortalResult<PortalGroupView>.Ok(group, group is null ? "未加入团队。" : "读取成功。"));
    }

    [HttpGet("group/{groupId:int}/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalGroupView>>> Detail(int groupId, string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalGroupView>.Fail("找不到该卡片。"));

        var group = await _social.GetGroup(groupId, card.Id);
        return group is null
            ? NotFound(PortalResult<PortalGroupView>.Fail("团队不存在。"))
            : Ok(PortalResult<PortalGroupView>.Ok(group, "读取成功。"));
    }

    [HttpGet("group/list/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalGroupPage>>> List(string accessCode, string chipId,
        [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalGroupPage>.Fail("找不到该卡片。"));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var (items, total) = await _social.ListRecruiting(card.Id, keyword, page, pageSize);
        return Ok(PortalResult<PortalGroupPage>.Ok(new PortalGroupPage(items, total, page, pageSize), "读取成功。"));
    }

    [HttpGet("group/assets")]
    [Produces("application/json")]
    public ActionResult<PortalResult<PortalGroupAssetsView>> GroupAssets()
    {
        return Ok(PortalResult<PortalGroupAssetsView>.Ok(
            PortalSocialService.GetGroupAssets(_env.WebRootPath, _env.ContentRootPath),
            "读取成功。"));
    }

    [HttpPost("group/create")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalGroupView>>> Create([FromBody] GroupCreateRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<PortalGroupView>.Fail("找不到该卡片。"));

        var (ok, message, group) = await _social.Create(card.Id, new GroupEditRequest
        {
            GroupName = request.GroupName,
            Description = request.Description,
            EmblemBaseId = request.EmblemBaseId,
            EmblemPartsId = request.EmblemPartsId,
            EmblemEffectId = request.EmblemEffectId,
            PlateId = request.PlateId,
            Recruiting = request.Recruiting
        });

        return Ok(ok
            ? PortalResult<PortalGroupView>.Ok(group, message)
            : PortalResult<PortalGroupView>.Fail(message));
    }

    [HttpPost("group/join")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> Join([FromBody] GroupJoinRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.Join(card.Id, request.GroupId, request.Token);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("group/quit")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> Quit([FromBody] CardCredentialRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.Quit(card.Id);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("group/update")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> Update([FromBody] GroupUpdateRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.Update(card.Id, new GroupEditRequest
        {
            GroupName = request.GroupName,
            Description = request.Description,
            EmblemBaseId = request.EmblemBaseId,
            EmblemPartsId = request.EmblemPartsId,
            EmblemEffectId = request.EmblemEffectId,
            PlateId = request.PlateId,
            Recruiting = request.Recruiting
        });

        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("group/transfer")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> Transfer([FromBody] GroupTransferRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.Transfer(card.Id, request.TargetCardId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("group/kick")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> Kick([FromBody] GroupTransferRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.KickMember(card.Id, request.TargetCardId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("group/member-team-name")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> MemberTeamName([FromBody] GroupMemberTeamNameRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.UpdateGroupMemberTeamName(card.Id, request.TargetCardId, request.TeamName ?? string.Empty);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    // ---------------------------------------------------------------- 好友（游戏内固定搭档 TagTeam）

    [HttpGet("team/list/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<List<PortalTagTeamView>>>> TagTeams(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<List<PortalTagTeamView>>.Fail("找不到该卡片。"));

        return Ok(PortalResult<List<PortalTagTeamView>>.Ok(await _social.GetTagTeams(card.Id), "读取成功。"));
    }

    [HttpGet("team/detail/{partnerCardId:int}/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalTagTeamView>>> TagTeamDetail(int partnerCardId, string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalTagTeamView>.Fail("找不到该卡片。"));

        var team = await _social.GetTagTeamDetail(card.Id, partnerCardId);
        return team is null
            ? NotFound(PortalResult<PortalTagTeamView>.Fail("尚未关联该搭档。"))
            : Ok(PortalResult<PortalTagTeamView>.Ok(team, "读取成功。"));
    }

    [HttpPost("team/add-by-token")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> AddTagTeamByToken([FromBody] TagTeamTokenRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.AddTagTeamByToken(card.Id, request.Token ?? string.Empty);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("team/update")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> UpdateTagTeam([FromBody] TagTeamUpdateRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.UpdateTagTeam(card.Id, request.PartnerCardId, request.TeamName ?? string.Empty, request.OnlineTag);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("team/delete")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> DeleteTagTeam([FromBody] TagTeamDeleteRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.DeleteTagTeam(card.Id, request.PartnerCardId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    // ---------------------------------------------------------------- 邀请码

    [HttpPost("token/create")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalTokenView>>> CreateToken([FromBody] TokenCreateRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<PortalTokenView>.Fail("找不到该卡片。"));

        var (ok, message, token, expires) = await _social.CreateToken(card.Id, request.Kind ?? "partner");

        return Ok(ok
            ? PortalResult<PortalTokenView>.Ok(new PortalTokenView(token!, expires!.Value), message)
            : PortalResult<PortalTokenView>.Fail(message));
    }

    // ---------------------------------------------------------------- 旧网站好友（兼容保留）

    [HttpGet("friend/list/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalFriendListResult>>> Friends(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalFriendListResult>.Fail("找不到该卡片。"));

        return Ok(PortalResult<PortalFriendListResult>.Ok(await _social.Friends(card.Id), "读取成功。"));
    }

    [HttpPost("friend/request")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> RequestFriend([FromBody] FriendRequestRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.RequestFriend(card.Id, request.TargetChipId ?? string.Empty);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("friend/accept")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> AcceptFriend([FromBody] FriendTargetRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.AcceptFriend(card.Id, request.FriendCardId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("friend/remove")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> RemoveFriend([FromBody] FriendTargetRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.RemoveFriend(card.Id, request.FriendCardId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    // ---------------------------------------------------------------- 站内信

    [HttpGet("mail/list/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalMailPage>>> MailList(string accessCode, string chipId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalMailPage>.Fail("找不到该卡片。"));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var (items, total, unread) = await _social.ListMail(card.Id, page, pageSize);
        return Ok(PortalResult<PortalMailPage>.Ok(new PortalMailPage(items, total, unread, page, pageSize), "读取成功。"));
    }

    [HttpPost("mail/read")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> MailRead([FromBody] MailReadRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _social.ReadMail(card.Id, request.MailId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }
}

// ---------------------------------------------------------------- 契约

public record PortalResult<T>(bool Success, string Message, T? Data)
{
    public static PortalResult<T> Ok(T? data, string message) => new(true, message, data);

    public static PortalResult<T> Fail(string message) => new(false, message, default);
}

public record PortalGroupPage(List<PortalGroupView> Items, int Total, int Page, int PageSize);

public record PortalMailPage(List<MailView> Items, int Total, int Unread, int Page, int PageSize);

public record PortalTokenView(string Token, DateTime ExpiresAt);

public class CardCredentialRequest
{
    public string AccessCode { get; set; } = string.Empty;

    public string ChipId { get; set; } = string.Empty;
}

public class GroupCreateRequest : CardCredentialRequest
{
    public string? GroupName { get; set; }

    public string? Description { get; set; }

    public uint? EmblemBaseId { get; set; }

    public uint? EmblemPartsId { get; set; }

    public uint? EmblemEffectId { get; set; }

    public uint? PlateId { get; set; }

    public bool? Recruiting { get; set; }
}

public class GroupJoinRequest : CardCredentialRequest
{
    public int? GroupId { get; set; }

    public string? Token { get; set; }
}

public class GroupUpdateRequest : GroupCreateRequest
{
}

public class GroupTransferRequest : CardCredentialRequest
{
    public int TargetCardId { get; set; }
}

public class GroupMemberTeamNameRequest : CardCredentialRequest
{
    public int TargetCardId { get; set; }

    public string? TeamName { get; set; }
}

public class TagTeamTokenRequest : CardCredentialRequest
{
    public string? Token { get; set; }
}

public class TagTeamUpdateRequest : CardCredentialRequest
{
    public int PartnerCardId { get; set; }

    public string? TeamName { get; set; }

    public bool OnlineTag { get; set; }
}

public class TagTeamDeleteRequest : CardCredentialRequest
{
    public int PartnerCardId { get; set; }
}

public class TokenCreateRequest : CardCredentialRequest
{
    public string? Kind { get; set; }
}

public class MailReadRequest : CardCredentialRequest
{
    public int MailId { get; set; }
}

public class FriendRequestRequest : CardCredentialRequest
{
    public string? TargetChipId { get; set; }
}

public class FriendTargetRequest : CardCredentialRequest
{
    public int FriendCardId { get; set; }
}
