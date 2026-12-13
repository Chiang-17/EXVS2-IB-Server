using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards.Team;
using ServerInfinite.Models.Portal;
using ServerInfinite.Persistence;

namespace ServerInfinite.Portal;

/// <summary>
/// 网站侧社交：
/// - 好友（固定搭档）：直接对接游戏内 exvs2ob_tag_team_data 与 exvs2ob_online_pair，通过 25 位一次性好友码绑定；
/// - 团队（战队）：创建/加入/退出/转让/踢人/自定义队徽/一次性团队码/公开招募；
/// - 站内信：事件通知。
/// </summary>
public class PortalSocialService
{
    public const int MaxMembers = 50;
    public const int MaxTagTeams = 20;

    private const string TokenAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly ServerDbContext _context;

    public PortalSocialService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 查询

    public async Task<Models.Cards.CardProfile?> FindCard(string accessCode, string chipId)
    {
        return await _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AccessCode == accessCode && x.ChipId == chipId);
    }

    public async Task<PortalGroupView?> GetMyGroup(int cardId)
    {
        var member = await _context.PortalGroupMemberDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);
        if (member is null) return null;

        return await BuildView(member.GroupId, cardId);
    }

    public async Task<PortalGroupView?> GetGroup(int groupId, int viewerCardId)
    {
        return await BuildView(groupId, viewerCardId);
    }

    public async Task<(List<PortalGroupView> Items, int Total)> ListRecruiting(int viewerCardId, string? keyword,
        int page, int pageSize)
    {
        var query = _context.PortalGroupDbSet.AsNoTracking().Where(x => x.Recruiting);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            query = query.Where(x => x.GroupName.Contains(key) || x.Description.Contains(key));
        }

        var total = await query.CountAsync();
        var ids = await query.OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => x.Id).ToListAsync();

        var items = new List<PortalGroupView>();
        foreach (var id in ids)
        {
            if (await BuildView(id, viewerCardId) is { } view) items.Add(view);
        }

        return (items, total);
    }

    // ---------------------------------------------------------------- 好友（游戏内固定搭档 TagTeam）

    public async Task<List<PortalTagTeamView>> GetTagTeams(int cardId)
    {
        var cardIdUint = (uint) cardId;
        var rows = await _context.TagTeamDataDbSet.AsNoTracking()
            .Where(t => t.CardId == cardId || t.TeammateCardId == cardIdUint)
            .OrderBy(t => t.Id)
            .ToListAsync();

        if (rows.Count == 0) return new List<PortalTagTeamView>();

        var pairedTeamIds = (await _context.OnlinePairDbSet.AsNoTracking()
            .Where(p => p.CardId == cardId)
            .Select(p => p.TeamId)
            .ToListAsync()).ToHashSet();

        var partnerIds = rows
            .Select(r => r.CardId == cardId ? (int) r.TeammateCardId : r.CardId)
            .Distinct()
            .ToList();

        var summaries = await LoadCardSummaries(partnerIds);

        var teamIdsUint = rows.Select(r => (uint) r.Id).ToList();
        var teamBattleRows = await _context.BattleHistoryDbSet.AsNoTracking()
            .Where(b => b.CardId == cardId && teamIdsUint.Contains(b.TeamId))
            .Select(b => new { b.TeamId, b.IsWin, b.PlayedAt })
            .ToListAsync();

        var teamHistories = teamBattleRows
            .GroupBy(b => b.TeamId)
            .ToDictionary(g => g.Key, g => new
            {
                Battles = g.Count(),
                Wins = g.Count(x => x.IsWin),
                LastPlayed = g.Max(x => x.PlayedAt)
            });

        var result = new List<PortalTagTeamView>(rows.Count);
        foreach (var r in rows)
        {
            var partnerId = r.CardId == cardId ? (int) r.TeammateCardId : r.CardId;
            summaries.TryGetValue(partnerId, out var p);
            teamHistories.TryGetValue((uint) r.Id, out var hist);

            var teamBattles = hist?.Battles ?? 0;
            var teamWins = hist?.Wins ?? 0;
            var lastPlayed = hist is not null && hist.LastPlayed > 0
                ? hist.LastPlayed
                : (p?.LastPlayedAt ?? 0UL);

            result.Add(new PortalTagTeamView(
                r.Id,
                r.TeamName,
                partnerId,
                p?.UserName ?? "未知玩家",
                pairedTeamIds.Contains(r.Id),
                r.OnlineRankPoint,
                p?.MsId ?? 0u,
                p?.PlayerLevel ?? 1u,
                p?.BadgeId ?? 0u,
                p?.OpenPlayerLevel ?? true,
                p?.SoloClassId ?? 1u,
                p?.SoloGrade ?? 10,
                p?.TeamClassId ?? 1u,
                p?.TeamGrade ?? 10,
                p?.TotalWin ?? 0u,
                p?.TotalLose ?? 0u,
                teamWins,
                teamBattles - teamWins,
                lastPlayed));
        }

        return result;
    }

    public async Task<PortalTagTeamView?> GetTagTeamDetail(int cardId, int partnerCardId)
    {
        var all = await GetTagTeams(cardId);
        return all.FirstOrDefault(x => x.PartnerCardId == partnerCardId);
    }

    public async Task<(bool Ok, string Message)> AddTagTeamByToken(int cardId, string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return (false, "请输入好友码。");

        var code = rawToken.Trim().ToUpperInvariant();
        var invite = await _context.PortalTokenDbSet
            .FirstOrDefaultAsync(x => x.Token == code && x.Kind == "partner" && !x.Used);

        if (invite is null || invite.ExpiresAt < DateTime.UtcNow)
            return (false, "好友码无效、已使用或已过期。");

        var partnerId = invite.OwnerCardId;
        if (partnerId == cardId)
            return (false, "不能添加自己为好友。");

        var partnerExists = await _context.CardProfiles.AsNoTracking().AnyAsync(x => x.Id == partnerId);
        if (!partnerExists)
            return (false, "目标卡片不存在。");

        var cardIdUint = (uint) cardId;
        var partnerIdUint = (uint) partnerId;

        var already = await _context.TagTeamDataDbSet.AsNoTracking().AnyAsync(t =>
            (t.CardId == cardId && t.TeammateCardId == partnerIdUint) ||
            (t.CardId == partnerId && t.TeammateCardId == cardIdUint));

        if (already)
            return (false, "对方已经是你的好友（固定搭档）。");

        var selfCount = await _context.TagTeamDataDbSet.AsNoTracking()
            .CountAsync(t => t.CardId == cardId || t.TeammateCardId == cardIdUint);
        var partnerCount = await _context.TagTeamDataDbSet.AsNoTracking()
            .CountAsync(t => t.CardId == partnerId || t.TeammateCardId == partnerIdUint);

        if (selfCount >= MaxTagTeams || partnerCount >= MaxTagTeams)
            return (false, $"双方最多可关联 {MaxTagTeams} 组固定搭档。");

        invite.Used = true;
        invite.UpdateTime = DateTime.Now;

        _context.TagTeamDataDbSet.Add(new TagTeamData
        {
            CardId = cardId,
            TeammateCardId = partnerIdUint,
            TeamName = "EXTREME TEAM",
            OnlineRankPoint = 0,
            BackgroundPartsId = 0,
            EffectId = 0,
            EmblemId = 0,
            SkillPoint = 0,
            SkillPointBoost = 0,
            BgmId = 0,
            NameColorId = 0,
            BoostRemains = 9999
        });

        await AddMail(partnerId, "system", "好友已添加", "另一位玩家使用了你的好友码，固定搭档关系已建立。", 0);
        await _context.SaveChangesAsync();
        return (true, "好友添加成功。");
    }

    public async Task<(bool Ok, string Message)> UpdateTagTeam(int cardId, int partnerCardId, string teamName, bool onlineTag)
    {
        var name = (teamName ?? string.Empty).Trim();
        if (name.Length is < 1 or > 12)
            return (false, "队伍名称不能为空且不能超过 12 个字符。");

        var cardIdUint = (uint) cardId;
        var partnerIdUint = (uint) partnerCardId;

        var team = await _context.TagTeamDataDbSet.FirstOrDefaultAsync(t =>
            (t.CardId == cardId && t.TeammateCardId == partnerIdUint) ||
            (t.CardId == partnerCardId && t.TeammateCardId == cardIdUint));

        if (team is null)
            return (false, "搭档记录不存在。");

        team.TeamName = name;
        team.UpdateTime = DateTime.Now;

        var existingPairs = await _context.OnlinePairDbSet
            .Where(p => p.CardId == cardId && p.TeamId == team.Id)
            .ToListAsync();
        if (existingPairs.Count > 0)
        {
            _context.OnlinePairDbSet.RemoveRange(existingPairs);
        }

        if (onlineTag)
        {
            _context.OnlinePairDbSet.Add(new OnlinePair
            {
                CardId = cardId,
                TeamId = team.Id
            });
        }

        await _context.SaveChangesAsync();
        return (true, "队伍资料已保存。");
    }

    public async Task<(bool Ok, string Message)> DeleteTagTeam(int cardId, int partnerCardId)
    {
        var cardIdUint = (uint) cardId;
        var partnerIdUint = (uint) partnerCardId;

        var team = await _context.TagTeamDataDbSet.FirstOrDefaultAsync(t =>
            (t.CardId == cardId && t.TeammateCardId == partnerIdUint) ||
            (t.CardId == partnerCardId && t.TeammateCardId == cardIdUint));

        if (team is null)
            return (false, "搭档记录不存在。");

        var pairs = await _context.OnlinePairDbSet
            .Where(p => p.TeamId == team.Id)
            .ToListAsync();
        if (pairs.Count > 0)
        {
            _context.OnlinePairDbSet.RemoveRange(pairs);
        }

        var teamSettings = await _context.TeamSettingDbSet
            .Where(s =>
                (s.CardId == cardId && s.QuickOnlineTagCardId == partnerIdUint) ||
                (s.CardId == partnerCardId && s.QuickOnlineTagCardId == cardIdUint))
            .ToListAsync();
        foreach (var setting in teamSettings)
        {
            setting.QuickOnlineTagCardId = 0;
            setting.UpdateTime = DateTime.Now;
        }

        _context.TagTeamDataDbSet.Remove(team);
        await _context.SaveChangesAsync();
        return (true, "已解除好友搭档关系。");
    }

    // ---------------------------------------------------------------- 战队操作

    public async Task<(bool Ok, string Message, PortalGroupView? Group)> Create(int cardId, GroupEditRequest request)
    {
        var exists = await _context.PortalGroupMemberDbSet.AnyAsync(x => x.CardId == cardId);
        if (exists) return (false, "你已经加入了一个团队。", null);

        var name = (request.GroupName ?? string.Empty).Trim();
        if (name.Length is < 1 or > 12) return (false, "团队名称为 1 到 12 个字符。", null);

        if (await _context.PortalGroupDbSet.AnyAsync(x => x.GroupName == name))
            return (false, "该团队名称已被使用。", null);

        var group = new PortalGroup
        {
            LeaderCardId = cardId,
            GroupName = name,
            Description = Truncate(request.Description, 200),
            EmblemBaseId = request.EmblemBaseId ?? 0,
            EmblemPartsId = request.EmblemPartsId ?? 0,
            EmblemEffectId = request.EmblemEffectId ?? 0,
            PlateId = request.PlateId ?? 1,
            Recruiting = request.Recruiting ?? true
        };

        _context.PortalGroupDbSet.Add(group);
        await _context.SaveChangesAsync();

        _context.PortalGroupMemberDbSet.Add(new PortalGroupMember
        {
            GroupId = group.Id,
            CardId = cardId,
            Role = 1
        });

        await AddMail(cardId, "group", "团队已创建", $"已创建团队「{name}」。", group.Id);
        await _context.SaveChangesAsync();

        return (true, "团队已创建。", await BuildView(group.Id, cardId));
    }

    public async Task<(bool Ok, string Message)> Join(int cardId, int? groupId, string? token)
    {
        if (await _context.PortalGroupMemberDbSet.AnyAsync(x => x.CardId == cardId))
            return (false, "你已经加入了一个团队。");

        int targetId;

        if (!string.IsNullOrWhiteSpace(token))
        {
            var code = token.Trim().ToUpperInvariant();
            var invite = await _context.PortalTokenDbSet
                .FirstOrDefaultAsync(x => x.Token == code && x.Kind == "group" && !x.Used);

            if (invite is null || invite.ExpiresAt < DateTime.UtcNow) return (false, "团队邀请码无效或已过期。");

            invite.Used = true;
            invite.UpdateTime = DateTime.Now;
            targetId = invite.GroupId;
        }
        else if (groupId is not null)
        {
            targetId = groupId.Value;
        }
        else
        {
            return (false, "请提供团队邀请码或选择公开招募中的团队。");
        }

        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.Id == targetId);
        if (group is null) return (false, "团队不存在。");

        if (!group.Recruiting && string.IsNullOrWhiteSpace(token)) return (false, "该团队未开放公开招募。");

        var count = await _context.PortalGroupMemberDbSet.CountAsync(x => x.GroupId == targetId);
        if (count >= MaxMembers) return (false, "团队人数已满。");

        _context.PortalGroupMemberDbSet.Add(new PortalGroupMember
        {
            GroupId = targetId,
            CardId = cardId,
            Role = 0
        });

        await AddMail(group.LeaderCardId, "group", "有新的成员加入",
            $"玩家已加入你的团队「{group.GroupName}」。", targetId);

        await _context.SaveChangesAsync();
        return (true, "已加入团队。");
    }

    public async Task<(bool Ok, string Message)> Quit(int cardId)
    {
        var member = await _context.PortalGroupMemberDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);
        if (member is null) return (false, "你还没有加入团队。");

        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.Id == member.GroupId);

        if (member.Role == 1)
        {
            var others = await _context.PortalGroupMemberDbSet
                .Where(x => x.GroupId == member.GroupId && x.CardId != cardId)
                .OrderBy(x => x.Id)
                .ToListAsync();

            if (others.Count == 0)
            {
                _context.PortalGroupMemberDbSet.Remove(member);
                if (group is not null) _context.PortalGroupDbSet.Remove(group);
                await _context.SaveChangesAsync();
                return (true, "团队已解散。");
            }

            // 队长退出且仍有其他成员：自动顺延最早加入的成员为新队长
            var nextLeader = others[0];
            nextLeader.Role = 1;
            nextLeader.UpdateTime = DateTime.Now;
            if (group is not null)
            {
                group.LeaderCardId = nextLeader.CardId;
                group.UpdateTime = DateTime.Now;
                await AddMail(nextLeader.CardId, "group", "你成为了队长",
                    $"原队长已退出，你已成为团队「{group.GroupName}」的新队长。", group.Id);
            }

            _context.PortalGroupMemberDbSet.Remove(member);
            await _context.SaveChangesAsync();
            return (true, "已退出团队，队长已顺延给其他成员。");
        }

        _context.PortalGroupMemberDbSet.Remove(member);

        if (group is not null)
        {
            await AddMail(group.LeaderCardId, "group", "成员退出",
                $"有成员退出了你的团队「{group.GroupName}」。", group.Id);
        }

        await _context.SaveChangesAsync();
        return (true, "已退出团队。");
    }

    public async Task<(bool Ok, string Message)> Update(int cardId, GroupEditRequest request)
    {
        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId);
        if (group is null) return (false, "只有队长可以修改团队信息。");

        if (!string.IsNullOrWhiteSpace(request.GroupName))
        {
            var name = request.GroupName.Trim();
            if (name.Length > 12) return (false, "团队名称为 1 到 12 个字符。");

            if (await _context.PortalGroupDbSet.AnyAsync(x => x.GroupName == name && x.Id != group.Id))
                return (false, "该团队名称已被使用。");

            group.GroupName = name;
        }

        if (request.Description is not null) group.Description = Truncate(request.Description, 200);
        if (request.EmblemBaseId is not null) group.EmblemBaseId = request.EmblemBaseId.Value;
        if (request.EmblemPartsId is not null) group.EmblemPartsId = request.EmblemPartsId.Value;
        if (request.EmblemEffectId is not null) group.EmblemEffectId = request.EmblemEffectId.Value;
        if (request.PlateId is not null) group.PlateId = request.PlateId.Value;
        if (request.Recruiting is not null) group.Recruiting = request.Recruiting.Value;

        group.UpdateTime = DateTime.Now;

        await _context.SaveChangesAsync();
        return (true, "团队信息已保存。");
    }

    public async Task<(bool Ok, string Message)> Transfer(int cardId, int targetCardId)
    {
        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId);
        if (group is null) return (false, "只有队长可以转让队长。");

        var target = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == group.Id && x.CardId == targetCardId);

        if (target is null) return (false, "目标成员不在本团队。");

        var leader = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == group.Id && x.CardId == cardId);

        if (leader is not null) leader.Role = 0;

        target.Role = 1;
        group.LeaderCardId = targetCardId;
        group.UpdateTime = DateTime.Now;

        await AddMail(targetCardId, "group", "你成为了队长",
            $"你已成为团队「{group.GroupName}」的队长。", group.Id);

        await _context.SaveChangesAsync();
        return (true, "队长已转让。");
    }

    public async Task<(bool Ok, string Message)> KickMember(int leaderCardId, int targetCardId)
    {
        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == leaderCardId);
        if (group is null) return (false, "只有队长可以移出成员。");
        if (targetCardId == leaderCardId) return (false, "不能移出自己，请使用退出团队功能。");

        var target = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == group.Id && x.CardId == targetCardId);
        if (target is null) return (false, "目标成员不在本团队。");

        _context.PortalGroupMemberDbSet.Remove(target);
        await AddMail(targetCardId, "group", "已移出团队",
            $"你已被队长移出团队「{group.GroupName}」。", group.Id);

        await _context.SaveChangesAsync();
        return (true, "已移出该成员。");
    }

    public async Task<(bool Ok, string Message)> UpdateGroupMemberTeamName(int cardId, int targetCardId, string teamName)
    {
        var name = (teamName ?? string.Empty).Trim();
        if (name.Length is < 1 or > 12) return (false, "队伍名称不能为空且不能超过 12 个字符。");

        var selfMember = await _context.PortalGroupMemberDbSet.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CardId == cardId);
        if (selfMember is null) return (false, "你还没有加入团队。");

        var targetMember = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == selfMember.GroupId && x.CardId == targetCardId);
        if (targetMember is null || targetCardId == cardId) return (false, "目标成员不在本团队。");

        var cardIdUint = (uint) cardId;
        var targetIdUint = (uint) targetCardId;
        var tagTeam = await _context.TagTeamDataDbSet.FirstOrDefaultAsync(t =>
            (t.CardId == cardId && t.TeammateCardId == targetIdUint) ||
            (t.CardId == targetCardId && t.TeammateCardId == cardIdUint));

        if (tagTeam is not null)
        {
            tagTeam.TeamName = name;
            tagTeam.UpdateTime = DateTime.Now;
        }
        else
        {
            targetMember.TagName = name;
            targetMember.UpdateTime = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        return (true, "队伍名称已保存。");
    }

    public static PortalGroupAssetsView GetGroupAssets(string? webRootPath, string? contentRootPath = null)
    {
        var roots = new[]
        {
            webRootPath,
            string.IsNullOrEmpty(contentRootPath) ? null : Path.Combine(contentRootPath, "..", "WebUIInfinite", "Client", "wwwroot"),
            Path.Combine(AppContext.BaseDirectory, "wwwroot"),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "WebUIInfinite", "Client", "wwwroot")
        }
        .Where(p => !string.IsNullOrWhiteSpace(p))
        .Select(p => Path.GetFullPath(p!))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

        Dictionary<uint, string> LoadNames(string jsonFile)
        {
            var map = new Dictionary<uint, string>();
            var file = roots
                .Select(r => Path.Combine(r, "data", "team", jsonFile))
                .FirstOrDefault(File.Exists);
            if (file is null) return map;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    if (!el.TryGetProperty("Id", out var idEl) || !idEl.TryGetUInt32(out var id)) continue;
                    string? name = null;
                    foreach (var prop in new[] { "ValueCN", "Value", "ValueJP" })
                    {
                        if (el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                        {
                            name = v.GetString();
                            break;
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(name)) map[id] = name;
                }
            }
            catch
            {
                // 名称读取失败时回退为编号
            }
            return map;
        }

        List<PortalGroupAssetItem> Scan(string folder, string jsonFile, string noneLabel, string fallbackPrefix)
        {
            var names = LoadNames(jsonFile);
            var items = new List<PortalGroupAssetItem> { new(0, noneLabel) };

            var dir = roots
                .Select(r => Path.Combine(r, "images", "group", folder))
                .FirstOrDefault(Directory.Exists);
            if (dir is null) return items;

            var parsed = Directory.EnumerateFiles(dir, "*.webp")
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .Select(name => uint.TryParse(name, out var id) ? id : 0u)
                .Where(id => id > 0)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            foreach (var id in parsed)
            {
                var label = names.TryGetValue(id, out var n) ? n : $"{fallbackPrefix} #{id}";
                items.Add(new PortalGroupAssetItem(id, label));
            }

            return items;
        }

        return new PortalGroupAssetsView(
            Scan("background", "Backgrounds.json", "无背景", "背景"),
            Scan("Parts", "Emblems.json", "无图标", "图标"),
            Scan("Effect", "Effects.json", "无特效", "特效"));
    }

    // ---------------------------------------------------------------- 邀请码

    public async Task<(bool Ok, string Message, string? Token, DateTime? ExpiresAt)> CreateToken(int cardId, string kind)
    {
        kind = kind is "group" or "partner" ? kind : "partner";

        var group = kind == "group"
            ? await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId)
            : null;

        if (kind == "group" && group is null) return (false, "只有队长可以生成团队邀请码。", null, null);

        var oldTokens = await _context.PortalTokenDbSet
            .Where(x => x.OwnerCardId == cardId && x.Kind == kind && !x.Used)
            .ToListAsync();
        if (oldTokens.Count > 0)
        {
            _context.PortalTokenDbSet.RemoveRange(oldTokens);
        }

        var token = await GenerateUniqueToken();
        var expires = DateTime.UtcNow.AddHours(24);

        _context.PortalTokenDbSet.Add(new PortalToken
        {
            Token = token,
            Kind = kind,
            OwnerCardId = cardId,
            GroupId = group?.Id ?? 0,
            ExpiresAt = expires
        });

        await _context.SaveChangesAsync();
        return (true, "邀请码已生成。", token, expires);
    }

    private async Task<string> GenerateUniqueToken()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var buffer = RandomNumberGenerator.GetBytes(25);
            var chars = buffer.Select(b => TokenAlphabet[b % TokenAlphabet.Length]).ToArray();
            var token = new string(chars);

            if (!await _context.PortalTokenDbSet.AnyAsync(x => x.Token == token)) return token;
        }

        throw new InvalidOperationException("无法生成唯一邀请码。");
    }

    // ---------------------------------------------------------------- 站内信

    public async Task<(List<MailView> Items, int Total, int Unread)> ListMail(int cardId, int page, int pageSize)
    {
        var query = _context.PortalMailDbSet.AsNoTracking().Where(x => x.CardId == cardId);

        var total = await query.CountAsync();
        var unread = await query.CountAsync(x => !x.IsRead);

        var rows = await query.OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = rows.Select(x => new MailView(x.Id, x.Kind, x.Title, x.Body, x.IsRead, x.RelatedGroupId)).ToList();
        return (items, total, unread);
    }

    public async Task<(bool Ok, string Message)> ReadMail(int cardId, int mailId)
    {
        var mail = await _context.PortalMailDbSet.FirstOrDefaultAsync(x => x.Id == mailId && x.CardId == cardId);
        if (mail is null) return (false, "邮件不存在。");

        mail.IsRead = true;
        mail.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();
        return (true, "已标记为已读。");
    }

    private async Task AddMail(int cardId, string kind, string title, string body, int relatedGroupId)
    {
        _context.PortalMailDbSet.Add(new PortalMail
        {
            CardId = cardId,
            Kind = kind,
            Title = title,
            Body = body,
            RelatedGroupId = relatedGroupId
        });

        await Task.CompletedTask;
    }

    // ---------------------------------------------------------------- 兼容旧网站好友接口（保留避免编译/历史调用断裂）

    public async Task<PortalFriendListResult> Friends(int cardId)
    {
        var rows = await _context.PortalFriendDbSet.AsNoTracking()
            .Where(x => x.RequesterCardId == cardId || x.TargetCardId == cardId)
            .ToListAsync();

        var accepted = rows.Where(x => x.Status == 1).ToList();
        var incoming = rows.Where(x => x.Status == 0 && x.TargetCardId == cardId).ToList();
        var outgoing = rows.Where(x => x.Status == 0 && x.RequesterCardId == cardId).ToList();

        var otherIds = rows
            .Select(x => x.RequesterCardId == cardId ? x.TargetCardId : x.RequesterCardId)
            .Distinct()
            .ToList();

        var views = await BuildFriendViews(otherIds);

        PortalFriendView? Build(int otherId) => views.GetValueOrDefault(otherId);

        return new PortalFriendListResult(
            accepted.Select(x => Build(x.RequesterCardId == cardId ? x.TargetCardId : x.RequesterCardId))
                .Where(x => x is not null).Select(x => x!).ToList(),
            incoming.Select(x => Build(x.RequesterCardId)).Where(x => x is not null).Select(x => x!).ToList(),
            outgoing.Select(x => Build(x.TargetCardId)).Where(x => x is not null).Select(x => x!).ToList());
    }

    public async Task<(bool Ok, string Message)> RequestFriend(int cardId, string targetChipId)
    {
        if (string.IsNullOrWhiteSpace(targetChipId)) return (false, "请输入对方玩家 ID。");

        var target = await _context.CardProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ChipId == targetChipId.Trim());

        if (target is null) return (false, "找不到该玩家。");
        if (target.Id == cardId) return (false, "不能添加自己为好友。");

        var mine = await _context.PortalFriendDbSet
            .FirstOrDefaultAsync(x => x.RequesterCardId == cardId && x.TargetCardId == target.Id);
        if (mine is not null)
        {
            return mine.Status == 1 ? (false, "对方已经是你的好友。") : (false, "已经发送过好友申请。");
        }

        var reverse = await _context.PortalFriendDbSet
            .FirstOrDefaultAsync(x => x.RequesterCardId == target.Id && x.TargetCardId == cardId);

        if (reverse is not null)
        {
            if (reverse.Status == 1) return (false, "对方已经是你的好友。");

            reverse.Status = 1;
            reverse.UpdateTime = DateTime.Now;
            await _context.SaveChangesAsync();
            return (true, "已接受对方的好友申请。");
        }

        _context.PortalFriendDbSet.Add(new PortalFriend
        {
            RequesterCardId = cardId,
            TargetCardId = target.Id,
            Status = 0
        });

        await _context.SaveChangesAsync();
        return (true, "好友申请已发送。");
    }

    public async Task<(bool Ok, string Message)> AcceptFriend(int cardId, int requesterCardId)
    {
        var row = await _context.PortalFriendDbSet.FirstOrDefaultAsync(x =>
            x.RequesterCardId == requesterCardId && x.TargetCardId == cardId && x.Status == 0);

        if (row is null) return (false, "没有找到该好友申请。");

        row.Status = 1;
        row.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();
        return (true, "已添加好友。");
    }

    public async Task<(bool Ok, string Message)> RemoveFriend(int cardId, int friendCardId)
    {
        var rows = await _context.PortalFriendDbSet.Where(x =>
            (x.RequesterCardId == cardId && x.TargetCardId == friendCardId) ||
            (x.RequesterCardId == friendCardId && x.TargetCardId == cardId)).ToListAsync();

        if (rows.Count == 0) return (false, "你们还不是好友。");

        _context.PortalFriendDbSet.RemoveRange(rows);
        await _context.SaveChangesAsync();
        return (true, "已解除好友关系。");
    }

    // ---------------------------------------------------------------- 内部组装

    private sealed record CardSummary(
        int CardId,
        string ChipId,
        string UserName,
        ulong LastPlayedAt,
        uint MsId,
        uint PlayerLevel,
        uint BadgeId,
        bool OpenPlayerLevel,
        uint SoloClassId,
        int SoloGrade,
        uint TeamClassId,
        int TeamGrade,
        uint TotalWin,
        uint TotalLose);

    private async Task<Dictionary<int, CardSummary>> LoadCardSummaries(List<int> cardIds)
    {
        if (cardIds.Count == 0) return new Dictionary<int, CardSummary>();

        var cards = await _context.CardProfiles.AsNoTracking()
            .Where(x => cardIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ChipId, x.UserName, x.LastPlayedAt })
            .ToListAsync();

        var favs = await _context.FavouriteMobileSuitDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId) && x.MstMobileSuitId != 0)
            .OrderBy(x => x.Id)
            .Select(x => new { x.CardId, x.MstMobileSuitId })
            .ToListAsync();
        var msByCard = favs.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First().MstMobileSuitId);

        var levels = await _context.PlayerLevelDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId))
            .Select(x => new { x.CardId, x.PlayerLevelId, x.BadgeId })
            .ToListAsync();
        var levelByCard = levels.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First());

        var profiles = await _context.PlayerProfileDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId))
            .Select(x => new { x.CardId, x.OpenEchelon })
            .ToListAsync();
        var profileByCard = profiles.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First());

        var solos = await _context.SoloClassMatchRecordDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId))
            .Select(x => new { x.CardId, x.ClassId, x.Grade })
            .ToListAsync();
        var soloByCard = solos.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First());

        var teams = await _context.TeamClassMatchRecordDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId))
            .Select(x => new { x.CardId, x.ClassId, x.Grade })
            .ToListAsync();
        var teamByCard = teams.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First());

        var winLosses = await _context.WinLossRecordDbSet.AsNoTracking()
            .Where(x => cardIds.Contains(x.CardId))
            .Select(x => new { x.CardId, x.TotalWin, x.TotalLose })
            .ToListAsync();
        var wlByCard = winLosses.GroupBy(x => x.CardId).ToDictionary(g => g.Key, g => g.First());

        var result = new Dictionary<int, CardSummary>(cards.Count);
        foreach (var c in cards)
        {
            msByCard.TryGetValue(c.Id, out var msId);
            levelByCard.TryGetValue(c.Id, out var lv);
            profileByCard.TryGetValue(c.Id, out var pf);
            soloByCard.TryGetValue(c.Id, out var solo);
            teamByCard.TryGetValue(c.Id, out var team);
            wlByCard.TryGetValue(c.Id, out var wl);

            result[c.Id] = new CardSummary(
                c.Id,
                c.ChipId,
                c.UserName,
                c.LastPlayedAt,
                msId,
                lv?.PlayerLevelId ?? 1u,
                lv?.BadgeId ?? 0u,
                pf is null || pf.OpenEchelon != 0,
                solo?.ClassId ?? 1u,
                solo?.Grade ?? 10,
                team?.ClassId ?? 1u,
                team?.Grade ?? 10,
                wl?.TotalWin ?? 0u,
                wl?.TotalLose ?? 0u);
        }

        return result;
    }

    private async Task<Dictionary<int, PortalFriendView>> BuildFriendViews(List<int> cardIds)
    {
        if (cardIds.Count == 0) return new Dictionary<int, PortalFriendView>();

        var summaries = await LoadCardSummaries(cardIds);

        var groupNames = await (from member in _context.PortalGroupMemberDbSet.AsNoTracking()
                                join groupRow in _context.PortalGroupDbSet.AsNoTracking() on member.GroupId equals groupRow.Id
                                where cardIds.Contains(member.CardId)
                                select new { member.CardId, groupRow.GroupName })
            .ToDictionaryAsync(x => x.CardId, x => x.GroupName);

        var result = new Dictionary<int, PortalFriendView>();
        foreach (var kv in summaries)
        {
            var s = kv.Value;
            var battles = (int) (s.TotalWin + s.TotalLose);
            var wins = (int) s.TotalWin;

            result[s.CardId] = new PortalFriendView(
                s.CardId,
                s.ChipId,
                s.UserName,
                battles,
                wins,
                battles == 0 ? 0 : Math.Round(wins * 100d / battles, 1),
                s.LastPlayedAt,
                groupNames.GetValueOrDefault(s.CardId, string.Empty));
        }

        return result;
    }

    private async Task<PortalGroupView?> BuildView(int groupId, int viewerCardId)
    {
        var group = await _context.PortalGroupDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return null;

        var members = await _context.PortalGroupMemberDbSet.AsNoTracking()
            .Where(x => x.GroupId == groupId)
            .OrderByDescending(x => x.Role)
            .ThenBy(x => x.Id)
            .ToListAsync();

        var cardIds = members.Select(x => x.CardId).ToList();
        var cardIdsUint = cardIds.Select(x => (uint) x).ToList();
        var summaries = await LoadCardSummaries(cardIds);

        // 队内所有 TagTeam（计算团队总积分、最高分队伍、以及当前用户与各队员的组队关系）
        var intraTeams = await _context.TagTeamDataDbSet.AsNoTracking()
            .Where(t => cardIds.Contains(t.CardId) && cardIdsUint.Contains(t.TeammateCardId))
            .ToListAsync();

        var viewerTeamsByPartner = new Dictionary<int, TagTeamData>();
        foreach (var t in intraTeams)
        {
            if (t.CardId == viewerCardId)
                viewerTeamsByPartner[(int) t.TeammateCardId] = t;
            else if (t.TeammateCardId == (uint) viewerCardId)
                viewerTeamsByPartner[t.CardId] = t;
        }

        var viewerTeamIdsUint = viewerTeamsByPartner.Values.Select(t => (uint) t.Id).ToList();
        var viewerTeamHistories = viewerTeamIdsUint.Count == 0
            ? new Dictionary<uint, (int Battles, int Wins)>()
            : await _context.BattleHistoryDbSet.AsNoTracking()
                .Where(b => b.CardId == viewerCardId && viewerTeamIdsUint.Contains(b.TeamId))
                .GroupBy(b => b.TeamId)
                .Select(g => new { TeamId = g.Key, Battles = g.Count(), Wins = g.Count(x => x.IsWin) })
                .ToDictionaryAsync(x => x.TeamId, x => (x.Battles, x.Wins));

        var totalGroupWin = 0u;
        var totalGroupLose = 0u;

        var items = members.Select(x =>
        {
            summaries.TryGetValue(x.CardId, out var s);
            var wins = s?.TotalWin ?? 0u;
            var loses = s?.TotalLose ?? 0u;
            var battles = wins + loses;
            var rate = battles == 0 ? 0d : Math.Round(wins * 100d / battles, 1);

            totalGroupWin += wins;
            totalGroupLose += loses;

            viewerTeamsByPartner.TryGetValue(x.CardId, out var pairTeam);
            var teamBattles = 0;
            var teamWins = 0;
            if (pairTeam is not null && viewerTeamHistories.TryGetValue((uint) pairTeam.Id, out var h))
            {
                teamBattles = h.Battles;
                teamWins = h.Wins;
            }

            var teamName = pairTeam?.TeamName ?? x.TagName ?? string.Empty;

            return new PortalGroupMemberView(
                x.CardId,
                s?.UserName ?? "未知",
                x.Role,
                x.CardId == viewerCardId,
                battles,
                wins,
                rate,
                s?.MsId ?? 0u,
                s?.PlayerLevel ?? 1u,
                s?.BadgeId ?? 0u,
                s?.OpenPlayerLevel ?? true,
                s?.SoloClassId ?? 1u,
                s?.SoloGrade ?? 10,
                s?.TeamClassId ?? 1u,
                s?.TeamGrade ?? 10,
                s?.LastPlayedAt ?? 0UL,
                teamName,
                pairTeam?.OnlineRankPoint ?? 0,
                teamWins,
                teamBattles - teamWins);
        }).ToList();

        var totalGroupTagPoint = intraTeams.Sum(t => t.OnlineRankPoint);
        var bestTeam = intraTeams.OrderByDescending(t => t.OnlineRankPoint).FirstOrDefault();

        // 计算团队排名（按全员累计胜场降序，同胜场按 Id 升序）
        var allMembers = await _context.PortalGroupMemberDbSet.AsNoTracking()
            .Select(m => new { m.GroupId, m.CardId })
            .ToListAsync();
        var allCardIds = allMembers.Select(m => m.CardId).Distinct().ToList();
        var winsByCard = await _context.WinLossRecordDbSet.AsNoTracking()
            .Where(w => allCardIds.Contains(w.CardId))
            .Select(w => new { w.CardId, w.TotalWin })
            .ToListAsync();
        var winMap = winsByCard.GroupBy(w => w.CardId).ToDictionary(g => g.Key, g => g.First().TotalWin);

        var rankedGroups = allMembers
            .GroupBy(m => m.GroupId)
            .Select(g => new { GroupId = g.Key, Wins = g.Sum(m => (long) winMap.GetValueOrDefault(m.CardId, 0u)) })
            .OrderByDescending(x => x.Wins)
            .ThenBy(x => x.GroupId)
            .Select(x => x.GroupId)
            .ToList();

        var groupRank = rankedGroups.IndexOf(group.Id) + 1;
        if (groupRank <= 0) groupRank = 1;

        return new PortalGroupView(
            group.Id,
            group.GroupName,
            group.Description,
            group.LeaderCardId,
            group.LeaderCardId == viewerCardId,
            group.Recruiting,
            group.EmblemBaseId,
            group.EmblemPartsId,
            group.EmblemEffectId,
            group.PlateId,
            items.Count,
            items,
            groupRank,
            totalGroupTagPoint,
            bestTeam?.TeamName ?? string.Empty,
            bestTeam?.OnlineRankPoint ?? 0,
            totalGroupWin,
            totalGroupLose);
    }

    private static string Truncate(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }
}

// ---------------------------------------------------------------- 视图 / 请求模型

public record PortalTagTeamView(
    int TeamId,
    string TeamName,
    int PartnerCardId,
    string PartnerName,
    bool OnlineTag,
    int GroupTagPoint,
    uint PartnerMsId,
    uint PartnerPlayerLevel,
    uint PartnerBadgeId,
    bool PartnerOpenPlayerLevel,
    uint PartnerSoloClassId,
    int PartnerSoloGrade,
    uint PartnerTeamClassId,
    int PartnerTeamGrade,
    uint PartnerWin,
    uint PartnerLose,
    int TeamWin,
    int TeamLose,
    ulong LastPlayedAt);

public record PortalGroupAssetItem(uint Id, string Name);

public record PortalGroupAssetsView(
    List<PortalGroupAssetItem> Bases,
    List<PortalGroupAssetItem> Parts,
    List<PortalGroupAssetItem> Effects);

public record PortalFriendView(
    int CardId,
    string ChipId,
    string Name,
    int BattleCount,
    int WinCount,
    double WinRate,
    ulong LastPlayedAt,
    string GroupName);

public record PortalFriendListResult(
    List<PortalFriendView> Friends,
    List<PortalFriendView> Incoming,
    List<PortalFriendView> Outgoing);

public record PortalGroupMemberView(
    int CardId,
    string Name,
    uint Role,
    bool IsSelf,
    uint BattleCount,
    uint WinCount,
    double WinRate,
    uint MsId = 0,
    uint PlayerLevel = 1,
    uint BadgeId = 0,
    bool OpenPlayerLevel = true,
    uint SoloClassId = 1,
    int SoloGrade = 10,
    uint TeamClassId = 1,
    int TeamGrade = 10,
    ulong LastPlayedAt = 0,
    string TeamName = "",
    int GroupTagPoint = 0,
    int TeamWin = 0,
    int TeamLose = 0);

public record PortalGroupView(
    int GroupId,
    string Name,
    string Description,
    int LeaderCardId,
    bool IsLeader,
    bool Recruiting,
    uint EmblemBaseId,
    uint EmblemPartsId,
    uint EmblemEffectId,
    uint PlateId,
    int MemberCount,
    List<PortalGroupMemberView> Members,
    int GroupRank = 1,
    int TotalGroupTagPoint = 0,
    string MaxTeamName = "",
    int MaxTeamPoint = 0,
    uint TotalGroupWin = 0,
    uint TotalGroupLose = 0);

public record MailView(int Id, string Kind, string Title, string Body, bool IsRead, int RelatedGroupId);

public class GroupEditRequest
{
    public string? GroupName { get; set; }

    public string? Description { get; set; }

    public uint? EmblemBaseId { get; set; }

    public uint? EmblemPartsId { get; set; }

    public uint? EmblemEffectId { get; set; }

    public uint? PlateId { get; set; }

    public bool? Recruiting { get; set; }
}
