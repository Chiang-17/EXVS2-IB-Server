using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Portal;

namespace ServerInfinite.Controllers.UI;

/// <summary>
/// 对局记录 + B 组接口：单场详情 / 按日历史 / 段位战记录 / 练习成绩 / 资料公开 / 收纳 / 随机姿势。
/// </summary>
[ApiController]
[Route("ui/portal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PortalRecordController : ControllerBase
{
    private readonly PortalRecordService _records;
    private readonly PortalSocialService _social;

    public PortalRecordController(PortalRecordService records, PortalSocialService social)
    {
        _records = records;
        _social = social;
    }

    // ---------------------------------------------------------------- 单场详情

    [HttpGet("battle/{accessCode}/{chipId}/{battleHistoryId:int}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<BattleDetailView>>> BattleDetail(string accessCode, string chipId,
        int battleHistoryId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<BattleDetailView>.Fail("找不到该卡片。"));

        var detail = await _records.BattleDetail(card.Id, battleHistoryId);
        return detail is null
            ? NotFound(PortalResult<BattleDetailView>.Fail("找不到该场对局。"))
            : Ok(PortalResult<BattleDetailView>.Ok(detail, "读取成功。"));
    }

    // ---------------------------------------------------------------- 按日历史

    [HttpGet("battle/days/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<List<BattleDayView>>>> BattleDays(string accessCode, string chipId,
        [FromQuery] string? mode, [FromQuery] ulong? from, [FromQuery] ulong? to)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<List<BattleDayView>>.Fail("找不到该卡片。"));

        var rows = await _records.BattleDays(card.Id, mode, from ?? 0, to ?? ulong.MaxValue);
        return Ok(PortalResult<List<BattleDayView>>.Ok(rows, "读取成功。"));
    }

    [HttpGet("battle/day/{accessCode}/{chipId}/{date}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<List<BattleDayItemView>>>> BattleDay(string accessCode, string chipId,
        string date, [FromQuery] string? mode)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<List<BattleDayItemView>>.Fail("找不到该卡片。"));

        if (!DateTime.TryParse(date, out var day)) return BadRequest(PortalResult<List<BattleDayItemView>>.Fail("日期格式不正确。"));

        var rows = await _records.BattleDayItems(card.Id, day, mode);
        return Ok(PortalResult<List<BattleDayItemView>>.Ok(rows, "读取成功。"));
    }

    // ---------------------------------------------------------------- 段位战记录

    [HttpGet("battle/class/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<ClassRecordView>>> ClassRecord(string accessCode, string chipId,
        [FromQuery] string? side)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<ClassRecordView>.Fail("找不到该卡片。"));

        var team = string.Equals(side, "team", StringComparison.OrdinalIgnoreCase);
        var record = await _records.ClassRecord(card.Id, team);

        return record is null
            ? NotFound(PortalResult<ClassRecordView>.Fail("该卡片没有段位战记录。"))
            : Ok(PortalResult<ClassRecordView>.Ok(record, "读取成功。"));
    }

    // ---------------------------------------------------------------- 路线战成绩

    [HttpGet("battle/route/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RouteRecordResult>>> RouteRecords(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<RouteRecordResult>.Fail("找不到该卡片。"));

        var result = await _records.RouteRecords(card.Id);
        return Ok(PortalResult<RouteRecordResult>.Ok(result, "读取成功。"));
    }

    [HttpGet("battle/route/{accessCode}/{chipId}/{difficulty:int}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RouteRecordView>>> RouteRecord(string accessCode, string chipId,
        int difficulty)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<RouteRecordView>.Fail("找不到该卡片。"));

        var record = await _records.RouteRecord(card.Id, (uint) difficulty);

        return record is null
            ? BadRequest(PortalResult<RouteRecordView>.Fail(
                $"路线难度为 1 到 {PortalRecordService.RouteDifficultyCount}。"))
            : Ok(PortalResult<RouteRecordView>.Ok(record, "读取成功。"));
    }

    // ---------------------------------------------------------------- VS.ルートバトル設定

    [HttpGet("route-battle/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RouteBattleSettingView>>> RouteBattle(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<RouteBattleSettingView>.Fail("找不到该卡片。"));

        return Ok(PortalResult<RouteBattleSettingView>.Ok(await _records.RouteBattleSettings(card.Id), "读取成功。"));
    }

    [HttpPost("route-battle")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RouteBattleSettingView>>> SaveRouteBattle(
        [FromBody] RouteBattleSettingRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<RouteBattleSettingView>.Fail("找不到该卡片。"));

        var view = await _records.UpsertRouteBattleSettings(card.Id, new RouteBattleSettingUpdate
        {
            PartnerMobileSuitId = request.PartnerMobileSuitId,
            BurstType = request.BurstType,
            UseOptions = request.UseOptions,
            BattleOption1 = request.BattleOption1,
            BattleOption2 = request.BattleOption2,
            BattleOption3 = request.BattleOption3
        });

        return Ok(PortalResult<RouteBattleSettingView>.Ok(view, "已保存。"));
    }

    // ---------------------------------------------------------------- 回放设置

    [HttpGet("replay-config/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<ReplayConfigView>>> ReplayConfig(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<ReplayConfigView>.Fail("找不到该卡片。"));

        return Ok(PortalResult<ReplayConfigView>.Ok(await _records.ReplayConfig(card.Id), "读取成功。"));
    }

    [HttpPost("replay-config")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<ReplayConfigView>>> SaveReplayConfig(
        [FromBody] ReplayConfigRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<ReplayConfigView>.Fail("找不到该卡片。"));

        var view = await _records.UpsertReplayConfig(card.Id, new ReplayConfigUpdate
        {
            View1 = request.View1,
            View2Player = request.View2Player,
            UseCustomizeBgmFlag = request.UseCustomizeBgmFlag,
            Timeline = request.Timeline,
            HideName = request.HideName
        });

        return Ok(PortalResult<ReplayConfigView>.Ok(view, "已保存。"));
    }

    // ---------------------------------------------------------------- 练习成绩

    [HttpGet("practice/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PracticeCourseView>>> Practice(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PracticeCourseView>.Fail("找不到该卡片。"));

        return Ok(PortalResult<PracticeCourseView>.Ok(await _records.PracticeCourse(card.Id), "读取成功。"));
    }

    [HttpPost("practice")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> SavePractice([FromBody] PracticeRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        await _records.UpsertPractice(card.Id, new PracticeUpsert
        {
            CourseId = request.CourseId,
            Score = request.Score,
            TimeSeconds = request.TimeSeconds
        });

        return Ok(PortalResult<object>.Ok(new { }, "已保存。"));
    }

    // ---------------------------------------------------------------- B 组：资料 / 收纳 / 姿势

    [HttpGet("settings/privacy/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PrivacyView>>> GetPrivacy(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PrivacyView>.Fail("找不到该卡片。"));

        var view = await _records.GetPrivacy(card.Id);
        return view is null
            ? NotFound(PortalResult<PrivacyView>.Fail("找不到该卡片的资料。"))
            : Ok(PortalResult<PrivacyView>.Ok(view, "读取成功。"));
    }

    [HttpPost("settings/privacy")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> SavePrivacy([FromBody] PrivacyRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _records.SavePrivacy(card.Id, new PrivacyUpdate
        {
            ContactQq = request.ContactQq,
            OpenEmailInfo = request.OpenEmailInfo,
            OpenGroupInfo = request.OpenGroupInfo,
            OpenSkillPointInfo = request.OpenSkillPointInfo,
            OpenRecord = request.OpenRecord,
            OpenEchelon = request.OpenEchelon,
            RandomStickerPose = request.RandomStickerPose,
            RecordDisplayMode = request.RecordDisplayMode,
            OpenFriendInfo = request.OpenFriendInfo
        });

        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    [HttpPost("archive/sticker")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> SaveArchive([FromBody] ArchiveRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _records.SaveArchive(card.Id, request.Kind ?? "background", request.Ids ?? new List<uint>());
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }
}

// ---------------------------------------------------------------- 请求体

public class ReplayConfigRequest : CardCredentialRequest
{
    public uint View1 { get; set; }

    public uint View2Player { get; set; }

    public uint UseCustomizeBgmFlag { get; set; }

    public uint Timeline { get; set; }

    public uint HideName { get; set; }
}

public class RouteBattleSettingRequest : CardCredentialRequest
{
    public uint PartnerMobileSuitId { get; set; }

    public uint BurstType { get; set; }

    public bool UseOptions { get; set; }

    public uint BattleOption1 { get; set; }

    public uint BattleOption2 { get; set; }

    public uint BattleOption3 { get; set; }
}

public class PracticeRequest : CardCredentialRequest{
    public uint CourseId { get; set; }

    public uint? Score { get; set; }

    public uint? TimeSeconds { get; set; }
}

public class PrivacyRequest : CardCredentialRequest
{
    public string? ContactQq { get; set; }

    public bool? OpenEmailInfo { get; set; }

    public bool? OpenGroupInfo { get; set; }

    public bool? OpenSkillPointInfo { get; set; }

    public bool? OpenRecord { get; set; }

    public bool? OpenEchelon { get; set; }

    public bool? RandomStickerPose { get; set; }

    public uint? RecordDisplayMode { get; set; }

    public bool? OpenFriendInfo { get; set; }
}

public class ArchiveRequest : CardCredentialRequest
{
    public string? Kind { get; set; }

    public List<uint>? Ids { get; set; }
}
