namespace WebUIInfinite.Client.Models;

/// <summary>站内信分页（对应 /ui/portal/mail/list）。</summary>
public class PortalMailPage
{
    public List<PortalMailItem> Items { get; set; } = new();

    public int Total { get; set; }

    public int Unread { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public class PortalMailItem
{
    public int Id { get; set; }

    public string Kind { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public int RelatedGroupId { get; set; }
}

/// <summary>战队分页（对应 /ui/portal/group/list）。</summary>
public class PortalGroupPage
{
    public List<PortalGroupView> Items { get; set; } = new();

    public int Total { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public class PortalGroupView
{
    public int GroupId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int LeaderCardId { get; set; }

    public bool IsLeader { get; set; }

    public bool Recruiting { get; set; }

    public int MemberCount { get; set; }

    public uint EmblemBaseId { get; set; }

    public uint EmblemPartsId { get; set; }

    public uint EmblemEffectId { get; set; }

    public uint PlateId { get; set; }

    public List<PortalGroupMemberView> Members { get; set; } = new();

    public int GroupRank { get; set; } = 1;

    public int TotalGroupTagPoint { get; set; }

    public string MaxTeamName { get; set; } = string.Empty;

    public int MaxTeamPoint { get; set; }

    public uint TotalGroupWin { get; set; }

    public uint TotalGroupLose { get; set; }
}

public class PortalGroupMemberView
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint Role { get; set; }

    public uint BattleCount { get; set; }

    public uint WinCount { get; set; }

    public double WinRate { get; set; }

    public bool IsSelf { get; set; }

    public uint MsId { get; set; }

    public uint PlayerLevel { get; set; } = 1;

    public uint BadgeId { get; set; }

    public bool OpenPlayerLevel { get; set; } = true;

    public uint SoloClassId { get; set; } = 1;

    public int SoloGrade { get; set; } = 10;

    public uint TeamClassId { get; set; } = 1;

    public int TeamGrade { get; set; } = 10;

    public ulong LastPlayedAt { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public int GroupTagPoint { get; set; }

    public int TeamWin { get; set; }

    public int TeamLose { get; set; }
}

public class PortalTagTeamView
{
    public int TeamId { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public int PartnerCardId { get; set; }

    public string PartnerName { get; set; } = string.Empty;

    public bool OnlineTag { get; set; }

    public int GroupTagPoint { get; set; }

    public uint PartnerMsId { get; set; }

    public uint PartnerPlayerLevel { get; set; } = 1;

    public uint PartnerBadgeId { get; set; }

    public bool PartnerOpenPlayerLevel { get; set; } = true;

    public uint PartnerSoloClassId { get; set; } = 1;

    public int PartnerSoloGrade { get; set; } = 10;

    public uint PartnerTeamClassId { get; set; } = 1;

    public int PartnerTeamGrade { get; set; } = 10;

    public uint PartnerWin { get; set; }

    public uint PartnerLose { get; set; }

    public int TeamWin { get; set; }

    public int TeamLose { get; set; }

    public ulong LastPlayedAt { get; set; }
}

public class PortalGroupAssetItem
{
    public uint Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class PortalGroupAssetsView
{
    public List<PortalGroupAssetItem> Bases { get; set; } = new();

    public List<PortalGroupAssetItem> Parts { get; set; } = new();

    public List<PortalGroupAssetItem> Effects { get; set; } = new();
}

public class PortalTokenView
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}

public class PortalFriendView
{
    public int CardId { get; set; }

    public string ChipId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int BattleCount { get; set; }

    public int WinCount { get; set; }

    public double WinRate { get; set; }

    public ulong LastPlayedAt { get; set; }

    public string GroupName { get; set; } = string.Empty;
}

public class PortalFriendListResult
{
    public List<PortalFriendView> Friends { get; set; } = new();

    public List<PortalFriendView> Incoming { get; set; } = new();

    public List<PortalFriendView> Outgoing { get; set; } = new();
}
