using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Models.Cards.Battle.History;
using ServerInfinite.Persistence;

namespace ServerInfinite.Portal;

/// <summary>
/// 对局记录 + B 组（资料公开 / 收纳 / 随机姿势 / 练习成绩）后端实现。
/// 说明：区分本服/外服玩家的身份规则暂缓，这里统一按 CardId 关联，ChipId 仅作为快照回传。
/// </summary>
public class PortalRecordService
{
    private readonly ServerDbContext _context;

    public PortalRecordService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 单场详情

    public async Task<BattleDetailView?> BattleDetail(int cardId, int battleHistoryId)
    {
        var history = await _context.BattleHistoryDbSet.AsNoTracking()
            .Include(x => x.BattleSelf)
            .Include(x => x.Ally)
            .Include(x => x.Targets)
            .Include(x => x.ActionLogs)
            .FirstOrDefaultAsync(x => x.Id == battleHistoryId && x.CardId == cardId);

        if (history is null) return null;

        return new BattleDetailView(
            history.Id,
            history.BattleMode,
            history.IsWin,
            history.PlayedAt,
            history.ElapsedSeconds,
            history.StageId,
            history.Score,
            history.ScoreRank,
            history.BurstType,
            history.BurstCount,
            history.TotalExBurstDamage,
            history.GivenDamage,
            history.TakenDamage,
            history.ComboGivenDamage,
            history.OverheatCount,
            history.ConsecutiveWinCount,
            history.NoDamageFlag,
            history.PerfectWinFlag,
            history.GreatWinFlag,
            history.CompleteDownFlag,
            history.CompleteDefeatFlag,
            ToPlayer(history.BattleSelf),
            history.Ally is null ? null : ToPlayer(history.Ally),
            history.Targets.OrderBy(x => x.Id).Select(ToPlayer).ToList(),
            history.ActionLogs.OrderBy(x => x.FrameTime)
                .Select(x => new BattleActionView(x.FrameTime, x.CardId, x.PlayerSlot, x.PlayerName, x.ActionType))
                .ToList());
    }

    private static BattlePlayerView? ToPlayer(BattlePerson? person)
    {
        if (person is null) return null;

        return new BattlePlayerView(
            (int) person.CardId,
            person.ChipId,
            person.PlayerName,
            person.ClassId,
            person.PrestigeId,
            person.LevelId,
            person.MobileSuitId,
            person.SkinId,
            person.Mastery,
            person.BurstType,
            person.DownNum,
            person.KillNum,
            person.PlayerSlot);
    }

    // ---------------------------------------------------------------- 按日历史

    /// <summary>按本地日期分组，返回每天的场次/胜负，用于"按日历史"列表。</summary>
    public async Task<List<BattleDayView>> BattleDays(int cardId, string? mode, ulong fromUnix, ulong toUnix)
    {
        // SQLite 无法翻译 ulong 比较，先取回再在内存里过滤
        var rows = await _context.BattleHistoryDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new { x.PlayedAt, x.IsWin, x.BattleMode })
            .ToListAsync();

        rows = rows.Where(x => x.PlayedAt >= fromUnix && x.PlayedAt <= toUnix).ToList();

        if (!string.IsNullOrWhiteSpace(mode) && mode != "all")
        {
            rows = rows.Where(x => MatchesMode(x.BattleMode, mode)).ToList();
        }

        return rows
            .GroupBy(x => DateTimeOffset.FromUnixTimeSeconds((long) x.PlayedAt).ToLocalTime().ToString("yyyy-MM-dd"))
            .OrderByDescending(g => g.Key)
            .Select(g => new BattleDayView(
                g.Key,
                g.Count(),
                g.Count(x => x.IsWin),
                g.Count(x => !x.IsWin)))
            .ToList();
    }

    /// <summary>某一天的战斗列表（用于点进某天）。</summary>
    public async Task<List<BattleDayItemView>> BattleDayItems(int cardId, DateTime day, string? mode = null)
    {
        var start = new DateTimeOffset(day.Date).ToUnixTimeSeconds();
        var end = new DateTimeOffset(day.Date.AddDays(1)).ToUnixTimeSeconds();

        var rows = await _context.BattleHistoryDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new BattleDayItemView(x.Id, x.PlayedAt, x.BattleMode, x.IsWin, x.Score, x.ElapsedSeconds))
            .ToListAsync();

        return rows
            .Where(x => x.PlayedAt >= (ulong) start && x.PlayedAt < (ulong) end)
            .Where(x => string.IsNullOrWhiteSpace(mode) || mode == "all" || MatchesMode(x.BattleMode, mode))
            .OrderByDescending(x => x.PlayedAt)
            .ToList();
    }

    /// <summary>
    /// 模式过滤：支持精确模式名（ClassMatchSolo 等），
    /// 也支持分组过滤 <c>classmatch</c> / <c>offline</c>（对应战绩页的排位 / 其他两块）。
    /// </summary>
    private static bool MatchesMode(string battleMode, string mode)
    {
        if (string.IsNullOrEmpty(battleMode))
        {
            return false;
        }

        if (mode.Equals("classmatch", StringComparison.OrdinalIgnoreCase))
        {
            return battleMode.StartsWith("ClassMatch", StringComparison.OrdinalIgnoreCase);
        }

        if (mode.Equals("offline", StringComparison.OrdinalIgnoreCase))
        {
            return battleMode.StartsWith("Offline", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(battleMode, mode, StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------- 段位战记录

    public async Task<ClassRecordView?> ClassRecord(int cardId, bool team)
    {
        uint classId;
        int grade;
        float rate;

        if (team)
        {
            var record = await _context.TeamClassMatchRecordDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);
            if (record is null) return null;

            classId = record.ClassId;
            grade = record.Grade;
            rate = record.Rate;
        }
        else
        {
            var record = await _context.SoloClassMatchRecordDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);
            if (record is null) return null;

            classId = record.ClassId;
            grade = record.Grade;
            rate = record.Rate;
        }

        var tier = Math.Clamp((int) classId, 1, 4);
        if (team && tier < 2) tier = 2;

        grade = Math.Clamp(grade <= 0 ? 10 : grade, 1, 11);
        if (tier < 4 && grade > 10) grade = 10;

        // 近 30 日的段位战对局（按日聚合）
        var from = (ulong) DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeSeconds();
        var classModes = team
            ? new[] { "ClassMatchTeam", "FesTeam", "FreeTeam" }
            : new[] { "ClassMatchSolo", "FesSolo", "FreeSolo" };

        var battles = await _context.BattleHistoryDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new { x.PlayedAt, x.IsWin, x.BattleMode })
            .ToListAsync();

        battles = battles.Where(x => x.PlayedAt >= from).ToList();

        var daily = battles
            .Where(x => classModes.Contains(x.BattleMode))
            .GroupBy(x => DateTimeOffset.FromUnixTimeSeconds((long) x.PlayedAt).ToLocalTime().ToString("MM/dd"))
            .OrderBy(g => g.Key)
            .Select(g => new ClassDailyView(g.Key, g.Count(), g.Count(x => x.IsWin), g.Count(x => !x.IsWin)))
            .ToList();

        return new ClassRecordView(team, tier, grade, Math.Round(rate, 2), daily);
    }

    // ---------------------------------------------------------------- 路线战成绩

    /// <summary>路线战难度数量：1 到 9，与 LoadCard 的 high_score_info 一一对应。</summary>
    public const int RouteDifficultyCount = 9;

    /// <summary>9 个难度的最佳成绩（没打过的难度返回空记录），外加当前"继续挑战"的存档进度。</summary>
    public async Task<RouteRecordResult> RouteRecords(int cardId)
    {
        var rows = await _context.RouteBattleHighScoreDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToListAsync();

        var byDifficulty = rows
            .GroupBy(x => x.Difficulty)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).Last());

        var records = Enumerable.Range(1, RouteDifficultyCount)
            .Select(i =>
            {
                var difficulty = (uint) i;
                return byDifficulty.TryGetValue(difficulty, out var row)
                    ? ToRouteView(row)
                    : new RouteRecordView(difficulty, 0, 0, 0, 0, 0, 0, 0, 0, false);
            })
            .ToList();

        var save = await _context.StageSaveDataDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);

        var progress = save is null
            ? null
            : new RouteProgressView(
                save.Difficulty,
                save.StageNum,
                save.PatternId,
                save.BossId1,
                save.BossId2,
                save.CurrentGauge,
                save.MaxGauge,
                save.MstMobileSuitId,
                Split(save.CustomChipIds));

        return new RouteRecordResult(RouteDifficultyCount, records, progress);
    }

    /// <summary>单个难度的最佳成绩；难度超出 1 到 9 时返回 null。</summary>
    public async Task<RouteRecordView?> RouteRecord(int cardId, uint difficulty)
    {
        if (difficulty is < 1 or > RouteDifficultyCount) return null;

        var row = await _context.RouteBattleHighScoreDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId && x.Difficulty == difficulty)
            .OrderBy(x => x.Id)
            .LastOrDefaultAsync();

        return row is null
            ? new RouteRecordView(difficulty, 0, 0, 0, 0, 0, 0, 0, 0, false)
            : ToRouteView(row);
    }

    private static RouteRecordView ToRouteView(RouteBattleHighScore row)
    {
        return new RouteRecordView(
            row.Difficulty,
            row.ClearTime1,
            row.ClearScore1,
            row.ClearTime2,
            row.ClearScore2,
            row.ClearTime3,
            row.ClearScore3,
            row.TotalClearTime,
            row.TotalClearScore,
            true)
        {
            NormalWinNum = row.NormalWinNum,
            EliteWinNum = row.EliteWinNum,
            BossWinNum = row.BossWinNum,
            PlayNum = row.PlayNum,
            ClearNum = row.ClearNum
        };
    }

    // ---------------------------------------------------------------- VS.ルートバトル設定

    /// <summary>VS.ルートバトル 的出撃設定（CPU 僚機 / EX バースト / 出撃オプション开关）。</summary>
    public async Task<RouteBattleSettingView> RouteBattleSettings(int cardId)
    {
        var row = await _context.RouteBattleSettingDbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId);

        return row is null
            ? new RouteBattleSettingView(0, 0, false, 0, 0, 0)
            : new RouteBattleSettingView(row.PartnerMobileSuitId, row.BurstType, row.UseOptions,
                row.BattleOption1, row.BattleOption2, row.BattleOption3);
    }

    public async Task<RouteBattleSettingView> UpsertRouteBattleSettings(int cardId, RouteBattleSettingUpdate update)
    {
        var row = await _context.RouteBattleSettingDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);

        if (row is null)
        {
            row = new ServerInfinite.Models.Portal.RouteBattleSetting { CardId = cardId };
            _context.RouteBattleSettingDbSet.Add(row);
        }

        row.PartnerMobileSuitId = update.PartnerMobileSuitId;
        row.BurstType = update.BurstType;
        row.UseOptions = update.UseOptions;
        row.BattleOption1 = update.BattleOption1;
        row.BattleOption2 = update.BattleOption2;
        row.BattleOption3 = update.BattleOption3;
        row.UpdateTime = DateTime.Now;

        await _context.SaveChangesAsync();

        return new RouteBattleSettingView(row.PartnerMobileSuitId, row.BurstType, row.UseOptions,
            row.BattleOption1, row.BattleOption2, row.BattleOption3);
    }

    // ---------------------------------------------------------------- 回放设置

    /// <summary>玩家设置 → 回放设置（LoadReplayCard 的 replay_config）。</summary>
    public async Task<ReplayConfigView> ReplayConfig(int cardId)
    {
        var row = await _context.ReplayConfigDbSet.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId);

        return row is null
            ? new ReplayConfigView(0, 0, 0, 1, 0)
            : new ReplayConfigView(row.View1, row.View2Player, row.UseCustomizeBgmFlag, row.Timeline, row.HideName);
    }

    public async Task<ReplayConfigView> UpsertReplayConfig(int cardId, ReplayConfigUpdate update)
    {
        var row = await _context.ReplayConfigDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);

        if (row is null)
        {
            row = new ServerInfinite.Models.Portal.ReplayConfig { CardId = cardId };
            _context.ReplayConfigDbSet.Add(row);
        }

        row.View1 = update.View1;
        row.View2Player = update.View2Player;
        row.UseCustomizeBgmFlag = update.UseCustomizeBgmFlag;
        row.Timeline = update.Timeline;
        row.HideName = update.HideName;
        row.UpdateTime = DateTime.Now;

        await _context.SaveChangesAsync();

        return new ReplayConfigView(row.View1, row.View2Player, row.UseCustomizeBgmFlag, row.Timeline, row.HideName);
    }

    // ---------------------------------------------------------------- 练习成绩

    /// <summary>
    /// プラクティス（練習モード）成绩：汇总（总最高分 / 通关次数 / 全 S 次数）+ 各场景。
    /// 场景按 scene_seq 合并各难度，取最高分；页面会与固定的 1~6 合并展示。
    /// </summary>
    public async Task<PracticeCourseView> PracticeCourse(int cardId)
    {
        var summary = await _context.PracticeSummaryRecordDbSet.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId);

        var rows = await _context.PracticeSceneRecordDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .ToListAsync();

        var scenes = rows
            .GroupBy(x => x.SceneSeq)
            .Select(group => new PracticeSceneView(
                group.Key,
                group.Max(x => x.BestScore),
                (uint) group.Sum(x => x.PlayCount)))
            .OrderBy(scene => scene.SceneSeq)
            .ToList();

        return new PracticeCourseView(
            summary?.TotalHighScore ?? 0,
            summary?.ClearCount ?? 0,
            summary?.AllSClearCount ?? 0,
            scenes);
    }

    public async Task<List<PracticeRecordView>> PracticeRecords(int cardId)
    {
        return await _context.PortalPracticeRecordDbSet.AsNoTracking()
            .Where(x => x.CardId == cardId)
            .OrderBy(x => x.CourseId)
            .Select(x => new PracticeRecordView(x.CourseId, x.BestScore, x.BestTimeSeconds, x.ClearCount))
            .ToListAsync();
    }

    public async Task UpsertPractice(int cardId, PracticeUpsert update)
    {
        var row = await _context.PortalPracticeRecordDbSet
            .FirstOrDefaultAsync(x => x.CardId == cardId && x.CourseId == update.CourseId);

        if (row is null)
        {
            row = new ServerInfinite.Models.Portal.PortalPracticeRecord { CardId = cardId, CourseId = update.CourseId };
            _context.PortalPracticeRecordDbSet.Add(row);
        }

        if (update.Score is not null && update.Score.Value > row.BestScore) row.BestScore = update.Score.Value;
        if (update.TimeSeconds is not null && (row.BestTimeSeconds == 0 || update.TimeSeconds.Value < row.BestTimeSeconds))
            row.BestTimeSeconds = update.TimeSeconds.Value;

        row.ClearCount++;
        row.UpdateTime = DateTime.Now;

        await _context.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- B 组：资料 / 收纳 / 姿势

    public async Task<PrivacyView?> GetPrivacy(int cardId)
    {
        var profile = await _context.PlayerProfileDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);
        if (profile is null) return null;

        return new PrivacyView(
            profile.ContactQq,
            profile.OpenEmailInfo,
            profile.OpenGroupInfo,
            profile.OpenSkillPointInfo,
            profile.OpenRecord == 1,
            profile.OpenEchelon == 1,
            profile.RandomStickerPose,
            Split(profile.HiddenStickerBackgrounds),
            Split(profile.HiddenStickerEffects),
            profile.RecordDisplayMode,
            profile.OpenFriendInfo);
    }

    public async Task<(bool Ok, string Message)> SavePrivacy(int cardId, PrivacyUpdate update)
    {
        var profile = await _context.PlayerProfileDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);
        if (profile is null) return (false, "找不到该卡片的资料。");

        if (update.ContactQq is not null)
        {
            var qq = update.ContactQq.Trim();
            if (qq.Length > 20) return (false, "QQ 号过长。");
            profile.ContactQq = qq;
        }

        if (update.OpenEmailInfo is not null) profile.OpenEmailInfo = update.OpenEmailInfo.Value;
        if (update.OpenGroupInfo is not null) profile.OpenGroupInfo = update.OpenGroupInfo.Value;
        if (update.OpenSkillPointInfo is not null) profile.OpenSkillPointInfo = update.OpenSkillPointInfo.Value;
        if (update.OpenRecord is not null) profile.OpenRecord = update.OpenRecord.Value ? 1u : 0u;
        if (update.OpenEchelon is not null) profile.OpenEchelon = update.OpenEchelon.Value ? 1u : 0u;
        if (update.RandomStickerPose is not null) profile.RandomStickerPose = update.RandomStickerPose.Value;
        if (update.RecordDisplayMode is not null) profile.RecordDisplayMode = update.RecordDisplayMode.Value;
        if (update.OpenFriendInfo is not null) profile.OpenFriendInfo = update.OpenFriendInfo.Value;

        profile.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();

        return (true, "已保存。");
    }

    public async Task<(bool Ok, string Message)> SaveArchive(int cardId, string kind, IEnumerable<uint> ids)
    {
        var profile = await _context.PlayerProfileDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);
        if (profile is null) return (false, "找不到该卡片的资料。");

        var text = string.Join(',', ids.Distinct().OrderBy(x => x));

        if (kind.Equals("background", StringComparison.OrdinalIgnoreCase)) profile.HiddenStickerBackgrounds = text;
        else if (kind.Equals("effect", StringComparison.OrdinalIgnoreCase)) profile.HiddenStickerEffects = text;
        else return (false, "未知的收纳类型。");

        profile.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();

        return (true, "已保存。");
    }

    private static List<uint> Split(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new List<uint>();

        return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => uint.TryParse(x, out var value) ? value : 0u)
            .Where(x => x > 0)
            .ToList();
    }
}

// ---------------------------------------------------------------- 视图模型

public record BattlePlayerView(
    int CardId,
    string ChipId,
    string PlayerName,
    uint ClassId,
    uint PrestigeId,
    uint LevelId,
    uint MobileSuitId,
    uint SkinId,
    uint Mastery,
    uint BurstType,
    uint DownNum,
    uint KillNum,
    int PlayerSlot);

public record BattleActionView(uint FrameTime, int CardId, int PlayerSlot, string PlayerName, uint ActionType);

public record BattleDetailView(
    int BattleHistoryId,
    string BattleMode,
    bool IsWin,
    ulong PlayedAt,
    uint ElapsedSeconds,
    uint StageId,
    uint Score,
    uint ScoreRank,
    uint BurstType,
    uint BurstCount,
    uint TotalExBurstDamage,
    uint GivenDamage,
    uint TakenDamage,
    uint ComboGivenDamage,
    uint OverheatCount,
    uint ConsecutiveWinCount,
    bool NoDamageFlag,
    bool PerfectWinFlag,
    bool GreatWinFlag,
    bool CompleteDownFlag,
    bool CompleteDefeatFlag,
    BattlePlayerView? Self,
    BattlePlayerView? Ally,
    List<BattlePlayerView> Targets,
    List<BattleActionView> Actions);

public record BattleDayView(string Date, int Battles, int Wins, int Loses);

public record BattleDayItemView(int BattleHistoryId, ulong PlayedAt, string BattleMode, bool IsWin, uint Score, uint ElapsedSeconds);

public record ClassDailyView(string Date, int Battles, int Wins, int Loses);

public record ClassRecordView(bool Team, int ClassId, int Grade, double Rate, List<ClassDailyView> Daily);

public record PracticeRecordView(uint CourseId, uint BestScore, uint BestTimeSeconds, uint ClearCount);

public record PracticeSceneView(uint SceneSeq, uint BestScore, uint PlayCount);

public record PracticeCourseView(uint TotalHighScore, uint ClearCount, uint AllSClearCount, List<PracticeSceneView> Scenes);

public record RouteBattleSettingView(uint PartnerMobileSuitId, uint BurstType, bool UseOptions, uint BattleOption1, uint BattleOption2, uint BattleOption3)
{
    /// <summary>出撃オプション 所持ポイント（游戏协议不下发，固定值，与官方页面一致）。</summary>
    public uint OwnedPoints => RouteBattleOptionPoints;

    /// <summary>出撃オプション 所持ポイント上限。</summary>
    public static uint RouteBattleOptionPoints => 300;
}

public class RouteBattleSettingUpdate
{
    public uint PartnerMobileSuitId { get; set; }

    public uint BurstType { get; set; }

    public bool UseOptions { get; set; }

    public uint BattleOption1 { get; set; }

    public uint BattleOption2 { get; set; }

    public uint BattleOption3 { get; set; }
}

public record RouteRecordView(
    uint Difficulty,
    uint ClearTime1,
    uint ClearScore1,
    uint ClearTime2,
    uint ClearScore2,
    uint ClearTime3,
    uint ClearScore3,
    uint TotalClearTime,
    uint TotalClearScore,
    bool HasRecord)
{
    /// <summary>普通战累计完成次数。</summary>
    public uint NormalWinNum { get; init; }

    /// <summary>精英战累计完成次数。</summary>
    public uint EliteWinNum { get; init; }

    /// <summary>BOSS 战累计完成次数。</summary>
    public uint BossWinNum { get; init; }

    /// <summary>出场次数。</summary>
    public uint PlayNum { get; init; }

    /// <summary>通关次数。</summary>
    public uint ClearNum { get; init; }
}

public record ReplayConfigView(
    uint View1,
    uint View2Player,
    uint UseCustomizeBgmFlag,
    uint Timeline,
    uint HideName);

public class ReplayConfigUpdate
{
    public uint View1 { get; set; }

    public uint View2Player { get; set; }

    public uint UseCustomizeBgmFlag { get; set; }

    public uint Timeline { get; set; }

    public uint HideName { get; set; }
}

public record RouteProgressView(
    uint Difficulty,
    uint StageNum,
    uint PatternId,
    uint BossId1,
    uint? BossId2,
    uint CurrentGauge,
    uint MaxGauge,
    uint MstMobileSuitId,
    List<uint> CustomChipIds);

public record RouteRecordResult(int DifficultyCount, List<RouteRecordView> Records, RouteProgressView? Progress);

public class PracticeUpsert
{
    public uint CourseId { get; set; }

    public uint? Score { get; set; }

    public uint? TimeSeconds { get; set; }
}

public record PrivacyView(
    string ContactQq,
    bool OpenEmailInfo,
    bool OpenGroupInfo,
    bool OpenSkillPointInfo,
    bool OpenRecord,
    bool OpenEchelon,
    bool RandomStickerPose,
    List<uint> HiddenStickerBackgrounds,
    List<uint> HiddenStickerEffects,
    uint RecordDisplayMode,
    bool OpenFriendInfo);

public class PrivacyUpdate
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
