using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Models.Cards.Battle.History;
using ServerInfinite.Models.Cards.MobileSuit;
using ServerInfinite.Models.Cards.Replay;
using ServerInfinite.Models.Cards.Upload;
using ServerInfinite.Persistence;

namespace ServerInfinite.Portal;

/// <summary>
/// 站点统计与排行榜服务：
/// 覆盖官方 8 大排行榜（店内综合 / 段位战 / Extreme ∞ / 团队 / 机体使用率 / 机体熟练度 / 路线战高分 / 路线战竞速），
/// 均支持总榜（默认）与月度（本月/上月）切换及当前玩家「我的排名」；另含录像与截图管理。
/// </summary>
public class PortalStatsService
{
    private static readonly Lazy<Dictionary<uint, (string Name, uint Cost)>> SuitCatalog = new(LoadSuitCatalog);

    private readonly ServerDbContext _context;

    public PortalStatsService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 1. 店内综合排行

    public async Task<RankingResult<ShopRankRow>> ShopRanking(string? period, int? viewerCardId, int page, int pageSize)
    {
        var range = ResolvePeriodRange(period);
        List<ShopRankRow> items;

        if (range is null)
        {
            var cards = await _context.CardProfiles.AsNoTracking()
                .Select(c => new { c.Id, c.UserName })
                .ToDictionaryAsync(c => c.Id, c => c.UserName);

            var wlRows = await _context.Set<WinLossRecord>().AsNoTracking()
                .Select(x => new { x.CardId, x.TotalWin, x.TotalLose, x.ShuffleWin, x.ShuffleLose, x.TeamWin, x.TeamLose, x.ClassSoloWin, x.ClassSoloLose, x.ClassTeamWin, x.ClassTeamLose })
                .ToListAsync();

            var histRows = await _context.BattleHistoryDbSet.AsNoTracking()
                .Select(b => new { b.CardId, b.BattleMode, b.Score })
                .ToListAsync();

            var scoreByCard = histRows.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g =>
            {
                long spot = 0, cls = 0;
                foreach (var r in g)
                {
                    if (r.BattleMode is "ClassMatchSolo" or "ClassMatchTeam") cls += r.Score;
                    else if (r.BattleMode is "OfflineSolo" or "OfflineTeam") spot += r.Score;
                }
                return (Spot: spot, Class: cls);
            });

            var raw = new List<ShopRankRow>();
            foreach (var w in wlRows)
            {
                var wins = (long) w.TotalWin;
                var loses = (long) w.TotalLose;
                if (wins + loses <= 0) continue;

                scoreByCard.TryGetValue(w.CardId, out var sc);
                var totalPt = sc.Spot + sc.Class;
                raw.Add(new ShopRankRow(
                    w.CardId,
                    cards.GetValueOrDefault(w.CardId, "未知"),
                    wins,
                    loses,
                    Rate(wins, wins + loses),
                    0,
                    totalPt,
                    sc.Spot,
                    sc.Class));
            }

            items = raw
                .OrderByDescending(x => x.TotalPoints)
                .ThenByDescending(x => x.Wins)
                .ThenByDescending(x => x.WinRate)
                .ThenBy(x => x.CardId)
                .Select((x, i) => x with { Rank = i + 1 })
                .ToList();
        }
        else
        {
            var (start, end) = range.Value;
            var histRows = await _context.BattleHistoryDbSet.AsNoTracking()
                .Select(b => new { b.CardId, b.BattleMode, b.Score, b.IsWin, b.PlayedAt })
                .ToListAsync();

            var filtered = histRows.Where(b => b.PlayedAt >= start && b.PlayedAt < end).ToList();
            var cardIds = filtered.Select(b => b.CardId).Distinct().ToList();
            var cards = await LoadCardNames(cardIds);

            items = filtered
                .GroupBy(b => b.CardId)
                .Select(g =>
                {
                    long spot = 0, cls = 0, wins = 0, loses = 0;
                    foreach (var r in g)
                    {
                        if (r.IsWin) wins++; else loses++;
                        if (r.BattleMode is "ClassMatchSolo" or "ClassMatchTeam") cls += r.Score;
                        else if (r.BattleMode is "OfflineSolo" or "OfflineTeam") spot += r.Score;
                    }
                    return new ShopRankRow(
                        g.Key,
                        cards.GetValueOrDefault(g.Key, "未知"),
                        wins,
                        loses,
                        Rate(wins, wins + loses),
                        0,
                        spot + cls,
                        spot,
                        cls);
                })
                .OrderByDescending(x => x.TotalPoints)
                .ThenByDescending(x => x.Wins)
                .ThenByDescending(x => x.WinRate)
                .ThenBy(x => x.CardId)
                .Select((x, i) => x with { Rank = i + 1 })
                .ToList();
        }

        var allCardIds = items.Select(x => x.CardId).Distinct().ToList();
        if (allCardIds.Count > 0)
        {
            var favs = await _context.FavouriteMobileSuitDbSet.AsNoTracking()
                .Where(x => allCardIds.Contains(x.CardId) && x.MstMobileSuitId != 0)
                .OrderBy(x => x.Id)
                .Select(x => new { x.CardId, x.MstMobileSuitId })
                .ToListAsync();
            var favMsByCard = favs.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First().MstMobileSuitId);

            items = items
                .Select(x => favMsByCard.TryGetValue(x.CardId, out var msId) ? x with { FavouriteMsId = msId } : x)
                .ToList();
        }

        var myRank = viewerCardId.HasValue ? items.FirstOrDefault(x => x.CardId == viewerCardId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 2. 段位战排行 & 3. Extreme ∞

    public async Task<RankingResult<ClassRankRow>> ClassRanking(bool team, bool extremeOnly, string? period, int? viewerCardId, int page, int pageSize)
    {
        var raws = team
            ? await _context.Set<TeamClassMatchRecord>().AsNoTracking()
                .Select(x => new RawClass(x.CardId, x.ClassId, x.Grade, x.Rate))
                .ToListAsync()
            : await _context.Set<SoloClassMatchRecord>().AsNoTracking()
                .Select(x => new RawClass(x.CardId, x.ClassId, x.Grade, x.Rate))
                .ToListAsync();

        if (extremeOnly)
        {
            raws = raws.Where(x => x.ClassId == 4).ToList();
        }

        var cardIds = raws.Select(x => x.CardId).Distinct().ToList();
        var names = await LoadCardNames(cardIds);
        var modeName = team ? "ClassMatchTeam" : "ClassMatchSolo";
        var range = ResolvePeriodRange(period);

        var statsByCard = new Dictionary<int, (long Points, long Wins, long Loses)>();

        if (range is null)
        {
            var wl = await _context.Set<WinLossRecord>().AsNoTracking()
                .Where(w => cardIds.Contains(w.CardId))
                .Select(w => new { w.CardId, w.ClassSoloWin, w.ClassSoloLose, w.ClassTeamWin, w.ClassTeamLose })
                .ToListAsync();

            foreach (var w in wl)
            {
                var wins = team ? (long) w.ClassTeamWin : w.ClassSoloWin;
                var loses = team ? (long) w.ClassTeamLose : w.ClassSoloLose;
                statsByCard[w.CardId] = (0, wins, loses);
            }
        }
        else
        {
            var (start, end) = range.Value;
            var hist = await _context.BattleHistoryDbSet.AsNoTracking()
                .Where(b => b.BattleMode == modeName)
                .Select(b => new { b.CardId, b.Score, b.IsWin, b.PlayedAt })
                .ToListAsync();

            foreach (var g in hist.Where(b => b.PlayedAt >= start && b.PlayedAt < end).GroupBy(b => b.CardId))
            {
                long pts = 0, wins = 0, loses = 0;
                foreach (var r in g)
                {
                    pts += r.Score;
                    if (r.IsWin) wins++; else loses++;
                }
                statsByCard[g.Key] = (pts, wins, loses);
            }

            raws = raws.Where(r => statsByCard.ContainsKey(r.CardId)).ToList();
        }

        var items = raws
            .Select(x =>
            {
                var tier = Math.Clamp((int) x.ClassId, 1, 4);
                if (team && tier < 2) tier = 2;

                var grade = Math.Clamp(x.Grade, 1, 11);
                if (tier < 4 && grade > 10) grade = 10;

                statsByCard.TryGetValue(x.CardId, out var st);
                var pt = range is null ? (long) Math.Round(x.Rate) : st.Points;

                return new ClassRankRow(
                    x.CardId,
                    names.GetValueOrDefault(x.CardId, "未知"),
                    tier,
                    grade,
                    Math.Round(x.Rate, 2),
                    0,
                    pt,
                    st.Wins,
                    st.Loses,
                    Rate(st.Wins, st.Wins + st.Loses));
            })
            .OrderByDescending(x => range is null ? x.Rate : x.Points)
            .ThenByDescending(x => x.Wins)
            .ThenBy(x => x.CardId)
            .Select((x, i) => x with { Rank = i + 1 })
            .ToList();

        var myRank = viewerCardId.HasValue ? items.FirstOrDefault(x => x.CardId == viewerCardId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 4. 团队排行

    public async Task<RankingResult<GroupRankRow>> GroupRanking(string? period, int? viewerCardId, int page, int pageSize)
    {
        var groups = await _context.PortalGroupDbSet.AsNoTracking().ToListAsync();
        var members = await _context.PortalGroupMemberDbSet.AsNoTracking().ToListAsync();
        var range = ResolvePeriodRange(period);

        var statsByCard = new Dictionary<int, (long Wins, long Loses, long Points)>();

        if (range is null)
        {
            var wl = await _context.Set<WinLossRecord>().AsNoTracking()
                .Select(x => new { x.CardId, x.TotalWin, x.TotalLose })
                .ToListAsync();
            foreach (var w in wl)
            {
                statsByCard[w.CardId] = (w.TotalWin, w.TotalLose, w.TotalWin);
            }
        }
        else
        {
            var (start, end) = range.Value;
            var hist = await _context.BattleHistoryDbSet.AsNoTracking()
                .Select(b => new { b.CardId, b.IsWin, b.Score, b.PlayedAt })
                .ToListAsync();
            foreach (var g in hist.Where(b => b.PlayedAt >= start && b.PlayedAt < end).GroupBy(b => b.CardId))
            {
                long wins = 0, loses = 0, pts = 0;
                foreach (var r in g)
                {
                    if (r.IsWin) wins++; else loses++;
                    pts += r.Score;
                }
                statsByCard[g.Key] = (wins, loses, pts);
            }
        }

        int? viewerGroupId = viewerCardId.HasValue
            ? members.FirstOrDefault(m => m.CardId == viewerCardId.Value)?.GroupId
            : null;

        var items = groups.Select(g =>
            {
                var memberIds = members.Where(m => m.GroupId == g.Id).Select(m => m.CardId).ToList();
                var win = memberIds.Sum(id => statsByCard.GetValueOrDefault(id).Wins);
                var lose = memberIds.Sum(id => statsByCard.GetValueOrDefault(id).Loses);
                var pts = memberIds.Sum(id => statsByCard.GetValueOrDefault(id).Points);

                return new GroupRankRow(
                    g.Id,
                    g.GroupName,
                    memberIds.Count,
                    win,
                    lose,
                    Rate(win, win + lose),
                    pts,
                    g.EmblemBaseId,
                    g.EmblemPartsId,
                    g.EmblemEffectId);
            })
            .OrderByDescending(x => x.Points)
            .ThenByDescending(x => x.Wins)
            .ThenBy(x => x.GroupId)
            .Select((x, i) => x with { Rank = i + 1 })
            .ToList();

        var myRank = viewerGroupId.HasValue ? items.FirstOrDefault(x => x.GroupId == viewerGroupId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 5. 机体使用率排行

    public async Task<UsageRankingResult> UsageRanking(string? costType, string? keyword, string? period, int page, int pageSize)
    {
        var range = ResolvePeriodRange(period);
        List<UsageRow> items;
        long totalBattles;

        if (range is null)
        {
            var rows = await _context.MobileSuitUsageViews.AsNoTracking().ToListAsync();
            totalBattles = rows.Sum(x => (long) x.AggregatedTotalBattle);

            items = rows.Select(x =>
            {
                SuitCatalog.Value.TryGetValue(x.MstMobileSuitId, out var meta);
                return new UsageRow(
                    x.MstMobileSuitId,
                    string.IsNullOrEmpty(meta.Name) ? $"MS #{x.MstMobileSuitId}" : meta.Name,
                    meta.Cost,
                    x.AggregatedTotalBattle,
                    x.AggregatedTotalWin,
                    Rate(x.AggregatedTotalBattle, totalBattles),
                    Rate(x.AggregatedTotalWin, x.AggregatedTotalBattle),
                    0);
            }).ToList();
        }
        else
        {
            var (start, end) = range.Value;
            var hist = await _context.BattleHistoryDbSet.AsNoTracking()
                .Select(b => new { b.Id, b.IsWin, b.PlayedAt })
                .ToListAsync();
            var validHist = hist.Where(b => b.PlayedAt >= start && b.PlayedAt < end)
                .ToDictionary(b => b.Id, b => b.IsWin);

            var validIds = validHist.Keys.ToList();
            var selfRows = validIds.Count == 0
                ? new List<(int BattleHistoryId, uint MobileSuitId)>()
                : (await _context.BattleSelfDbSet.AsNoTracking()
                    .Where(s => validIds.Contains(s.BattleHistoryId))
                    .Select(s => new { s.BattleHistoryId, s.MobileSuitId })
                    .ToListAsync())
                    .Select(s => (s.BattleHistoryId, s.MobileSuitId))
                    .ToList();

            var grouped = selfRows
                .Where(s => s.MobileSuitId > 0)
                .GroupBy(s => s.MobileSuitId)
                .Select(g =>
                {
                    uint battles = (uint) g.Count();
                    uint wins = (uint) g.Count(x => validHist.GetValueOrDefault(x.BattleHistoryId));
                    return (MsId: g.Key, Battles: battles, Wins: wins);
                })
                .ToList();

            totalBattles = grouped.Sum(x => (long) x.Battles);
            items = grouped.Select(x =>
            {
                SuitCatalog.Value.TryGetValue(x.MsId, out var meta);
                return new UsageRow(
                    x.MsId,
                    string.IsNullOrEmpty(meta.Name) ? $"MS #{x.MsId}" : meta.Name,
                    meta.Cost,
                    x.Battles,
                    x.Wins,
                    Rate(x.Battles, totalBattles),
                    Rate(x.Wins, x.Battles),
                    0);
            }).ToList();
        }

        if (!string.IsNullOrWhiteSpace(costType) && costType != "0" && !string.Equals(costType, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (uint.TryParse(costType, out var cost)) items = items.Where(x => x.Cost == cost).ToList();
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            items = items.Where(x => x.Name.Contains(key, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var filteredTotal = items.Sum(x => (long) x.Battles);
        items = items
            .OrderByDescending(x => x.Battles)
            .ThenByDescending(x => x.Wins)
            .ThenBy(x => x.MstMobileSuitId)
            .Select((x, i) => x with { Rank = i + 1, UsageRate = Rate(x.Battles, filteredTotal) })
            .ToList();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return new UsageRankingResult(
            items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count,
            totalBattles,
            page,
            pageSize);
    }

    // ---------------------------------------------------------------- 6. 机体熟练度（使用次数排行）

    public async Task<RankingResult<MsMasteryRankRow>> MsMasteryRanking(uint msId, string? period, int? viewerCardId, int page, int pageSize)
    {
        var range = ResolvePeriodRange(period);
        List<(int CardId, uint UsedCount)> raw;

        if (range is null)
        {
            raw = (await _context.MobileSuitUsageDbSet.AsNoTracking()
                .Where(u => u.MstMobileSuitId == msId && u.MsUsedNum > 0)
                .Select(u => new { u.CardId, u.MsUsedNum })
                .ToListAsync())
                .Select(u => (u.CardId, u.MsUsedNum))
                .ToList();
        }
        else
        {
            var (start, end) = range.Value;
            var hist = await _context.BattleHistoryDbSet.AsNoTracking()
                .Select(b => new { b.Id, b.CardId, b.PlayedAt })
                .ToListAsync();
            var validIds = hist.Where(b => b.PlayedAt >= start && b.PlayedAt < end)
                .ToDictionary(b => b.Id, b => b.CardId);

            var ids = validIds.Keys.ToList();
            var selfRows = ids.Count == 0
                ? new List<int>()
                : await _context.BattleSelfDbSet.AsNoTracking()
                    .Where(s => s.MobileSuitId == msId && ids.Contains(s.BattleHistoryId))
                    .Select(s => s.BattleHistoryId)
                    .ToListAsync();

            raw = selfRows
                .Where(hid => validIds.ContainsKey(hid))
                .GroupBy(hid => validIds[hid])
                .Select(g => (g.Key, (uint) g.Count()))
                .ToList();
        }

        var cardIds = raw.Select(r => r.CardId).Distinct().ToList();
        var names = await LoadCardNames(cardIds);
        var levels = await _context.PlayerLevelDbSet.AsNoTracking()
            .Where(l => cardIds.Contains(l.CardId))
            .Select(l => new { l.CardId, l.PlayerLevelId, l.BadgeId })
            .ToListAsync();
        var lvMap = levels.GroupBy(l => l.CardId).ToDictionary(g => g.Key, g => g.First());

        var items = raw
            .OrderByDescending(r => r.UsedCount)
            .ThenBy(r => r.CardId)
            .Select((r, i) =>
            {
                lvMap.TryGetValue(r.CardId, out var lv);
                return new MsMasteryRankRow(
                    r.CardId,
                    names.GetValueOrDefault(r.CardId, "未知"),
                    msId,
                    r.UsedCount,
                    lv?.PlayerLevelId ?? 1u,
                    lv?.BadgeId ?? 0u,
                    i + 1);
            })
            .ToList();

        var myRank = viewerCardId.HasValue ? items.FirstOrDefault(x => x.CardId == viewerCardId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 7. 路线战高分排行

    public async Task<RankingResult<RouteScoreRankRow>> RouteScoreRanking(int? viewerCardId, int page, int pageSize)
    {
        var rows = await _context.RouteBattleHighScoreDbSet.AsNoTracking()
            .Select(r => new { r.CardId, r.TotalClearScore, r.ClearScore1, r.ClearScore2, r.ClearScore3, r.ClearNum })
            .ToListAsync();

        var bestByCard = rows
            .GroupBy(r => r.CardId)
            .Select(g =>
            {
                uint bestScore = 0;
                uint clearCount = 0;
                foreach (var r in g)
                {
                    var rowBest = Math.Max(r.TotalClearScore, Math.Max(r.ClearScore1, Math.Max(r.ClearScore2, r.ClearScore3)));
                    if (rowBest > bestScore) bestScore = rowBest;
                    clearCount += r.ClearNum;
                }
                return (CardId: g.Key, BestScore: bestScore, ClearCount: clearCount);
            })
            .Where(x => x.BestScore > 0)
            .OrderByDescending(x => x.BestScore)
            .ThenByDescending(x => x.ClearCount)
            .ThenBy(x => x.CardId)
            .ToList();

        var names = await LoadCardNames(bestByCard.Select(x => x.CardId).ToList());

        var items = bestByCard
            .Select((x, i) => new RouteScoreRankRow(
                x.CardId,
                names.GetValueOrDefault(x.CardId, "未知"),
                x.BestScore,
                x.ClearCount,
                i + 1))
            .ToList();

        var myRank = viewerCardId.HasValue ? items.FirstOrDefault(x => x.CardId == viewerCardId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 8. 路线战竞速排行

    public async Task<RankingResult<RouteTimeRankRow>> RouteTimeRanking(int? viewerCardId, int page, int pageSize)
    {
        var rows = await _context.RouteBattleHighScoreDbSet.AsNoTracking()
            .Select(r => new { r.CardId, r.TotalClearTime, r.ClearTime1, r.ClearTime2, r.ClearTime3, r.ClearNum })
            .ToListAsync();

        var bestByCard = rows
            .GroupBy(r => r.CardId)
            .Select(g =>
            {
                uint bestTime = uint.MaxValue;
                uint clearCount = 0;
                foreach (var r in g)
                {
                    if (r.TotalClearTime > 0 && r.TotalClearTime < bestTime) bestTime = r.TotalClearTime;
                    clearCount += r.ClearNum;
                }
                return (CardId: g.Key, BestTime: bestTime == uint.MaxValue ? 0u : bestTime, ClearCount: clearCount);
            })
            .Where(x => x.BestTime > 0)
            .OrderBy(x => x.BestTime)
            .ThenByDescending(x => x.ClearCount)
            .ThenBy(x => x.CardId)
            .ToList();

        var names = await LoadCardNames(bestByCard.Select(x => x.CardId).ToList());

        var items = bestByCard
            .Select((x, i) => new RouteTimeRankRow(
                x.CardId,
                names.GetValueOrDefault(x.CardId, "未知"),
                x.BestTime,
                x.ClearCount,
                i + 1))
            .ToList();

        var myRank = viewerCardId.HasValue ? items.FirstOrDefault(x => x.CardId == viewerCardId.Value) : null;
        return Paginate(items, page, pageSize, myRank);
    }

    // ---------------------------------------------------------------- 录像 / 截图

    public async Task<List<ReplayRow>> ReplayList(int cardId)
    {
        var own = await _context.Set<UploadReplay>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new ReplayRow(x.ReplayId, x.Filename, x.ReplaySize, x.PlayedAt, x.StageId, false))
            .ToListAsync();

        var shared = await _context.Set<SharedUploadReplay>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .Select(x => new ReplayRow(x.ReplayId, x.Filename, x.ReplaySize, x.PlayedAt, x.StageId, true))
            .ToListAsync();

        return own.Concat(shared).OrderByDescending(x => x.PlayedAt).ToList();
    }

    public async Task<(bool Ok, string Message)> DeleteReplay(int cardId, int replayId, bool shared)
    {
        if (shared)
        {
            var sharedRow = await _context.Set<SharedUploadReplay>().FirstOrDefaultAsync(x => x.ReplayId == replayId && x.CardId == cardId);
            if (sharedRow is null) return (false, "录像不存在。");

            _context.Set<SharedUploadReplay>().Remove(sharedRow);
        }
        else
        {
            var row = await _context.Set<UploadReplay>().FirstOrDefaultAsync(x => x.ReplayId == replayId && x.CardId == cardId);
            if (row is null) return (false, "录像不存在。");

            _context.Set<UploadReplay>().Remove(row);
        }

        await _context.SaveChangesAsync();
        return (true, "已删除。");
    }

    public async Task<List<CaptureRow>> CaptureList(int cardId)
    {
        return await _context.Set<UploadImage>().AsNoTracking()
            .Where(x => x.CardId == cardId)
            .OrderByDescending(x => x.ImageId)
            .Select(x => new CaptureRow(x.ImageId, x.Filename, x.CreateTime))
            .ToListAsync();
    }

    public async Task<(bool Ok, string Message)> DeleteCapture(int cardId, int imageId)
    {
        var row = await _context.Set<UploadImage>().FirstOrDefaultAsync(x => x.ImageId == imageId && x.CardId == cardId);
        if (row is null) return (false, "截图不存在。");

        _context.Set<UploadImage>().Remove(row);
        await _context.SaveChangesAsync();
        return (true, "已删除。");
    }

    // ---------------------------------------------------------------- 工具

    private async Task<Dictionary<int, string>> LoadCardNames(List<int> cardIds)
    {
        if (cardIds.Count == 0) return new Dictionary<int, string>();
        return await _context.CardProfiles.AsNoTracking()
            .Where(c => cardIds.Contains(c.Id))
            .Select(c => new { c.Id, c.UserName })
            .ToDictionaryAsync(c => c.Id, c => c.UserName);
    }

    private static RankingResult<T> Paginate<T>(List<T> items, int page, int pageSize, T? myRank)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return new RankingResult<T>(
            items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            items.Count,
            page,
            pageSize,
            myRank);
    }

    private static (ulong Start, ulong End)? ResolvePeriodRange(string? period)
    {
        if (string.IsNullOrWhiteSpace(period) || string.Equals(period, "all", StringComparison.OrdinalIgnoreCase))
            return null;

        var now = DateTimeOffset.Now;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);

        if (string.Equals(period, "thisMonth", StringComparison.OrdinalIgnoreCase))
        {
            var nextStart = monthStart.AddMonths(1);
            return ((ulong) monthStart.ToUnixTimeSeconds(), (ulong) nextStart.ToUnixTimeSeconds());
        }

        if (string.Equals(period, "lastMonth", StringComparison.OrdinalIgnoreCase))
        {
            var prevStart = monthStart.AddMonths(-1);
            return ((ulong) prevStart.ToUnixTimeSeconds(), (ulong) monthStart.ToUnixTimeSeconds());
        }

        return null;
    }

    private static double Rate(long part, long total) => total <= 0 ? 0 : Math.Round(part * 100.0 / total, 2);

    private static Dictionary<uint, (string Name, uint Cost)> LoadSuitCatalog()
    {
        var result = new Dictionary<uint, (string, uint)>();

        try
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "wwwroot", "data", "MobileSuits.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", "MobileSuits.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "WebUIInfinite", "Client", "wwwroot", "data", "MobileSuits.json")
            };

            var path = candidates.FirstOrDefault(File.Exists);
            if (path is null) return result;

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (!item.TryGetProperty("Id", out var idElement)) continue;

                var id = idElement.GetUInt32();
                var name = item.TryGetProperty("ValueCN", out var cn) ? cn.GetString() : null;
                if (string.IsNullOrWhiteSpace(name) && item.TryGetProperty("Value", out var value)) name = value.GetString();

                var cost = item.TryGetProperty("Cost", out var costElement) ? costElement.GetUInt32() : 0u;
                result[id] = (name ?? "未知", cost);
            }
        }
        catch
        {
            // 素材目录缺失时不影响主体功能
        }

        return result;
    }
}

// ---------------------------------------------------------------- 行模型 / 结果

public record UsageRow(uint MstMobileSuitId, string Name, uint Cost, uint Battles, uint Wins, double UsageRate, double WinRate, int Rank);

public record UsageRankingResult(List<UsageRow> Items, int Total, long TotalBattles, int Page, int PageSize);

public record ClassRankRow(
    int CardId,
    string Name,
    int ClassId,
    int Grade,
    double Rate,
    int Rank,
    long Points = 0,
    long Wins = 0,
    long Loses = 0,
    double WinRate = 0);

public record ShopRankRow(
    int CardId,
    string Name,
    long Wins,
    long Loses,
    double WinRate,
    int Rank,
    long TotalPoints = 0,
    long SpotPoints = 0,
    long ClassPoints = 0,
    uint FavouriteMsId = 0);

public record GroupRankRow(
    int GroupId,
    string Name,
    int MemberCount,
    long Wins,
    long Loses,
    double WinRate,
    long Points = 0,
    uint EmblemBaseId = 0,
    uint EmblemPartsId = 0,
    uint EmblemEffectId = 0)
{
    public int Rank { get; init; }
}

public record MsMasteryRankRow(
    int CardId,
    string Name,
    uint MstMobileSuitId,
    uint UsedCount,
    uint PlayerLevel,
    uint BadgeId,
    int Rank);

public record RouteScoreRankRow(
    int CardId,
    string Name,
    uint BestScore,
    uint ClearCount,
    int Rank);

public record RouteTimeRankRow(
    int CardId,
    string Name,
    uint BestTimeSeconds,
    uint ClearCount,
    int Rank);

public record RankingResult<T>(List<T> Items, int Total, int Page, int PageSize, T? MyRank = default);

public record ReplayRow(int ReplayId, string Filename, uint Size, ulong PlayedAt, uint StageId, bool Shared);

public record CaptureRow(int ImageId, string Filename, DateTime CreatedAt);

internal readonly record struct RawClass(int CardId, uint ClassId, int Grade, float Rate);
