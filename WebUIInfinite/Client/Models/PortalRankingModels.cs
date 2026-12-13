namespace WebUIInfinite.Client.Models;

public class PortalRankingPage<T>
{
    public List<T> Items { get; set; } = new();

    public int Total { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public T? MyRank { get; set; }
}

public class PortalUsageRankingPage
{
    public List<PortalUsageRankRow> Items { get; set; } = new();

    public int Total { get; set; }

    public long TotalBattles { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public class PortalUsageRankRow
{
    public uint MstMobileSuitId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint Cost { get; set; }

    public uint Battles { get; set; }

    public uint Wins { get; set; }

    public double UsageRate { get; set; }

    public double WinRate { get; set; }

    public int Rank { get; set; }
}

public class PortalShopRankRow
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public long Wins { get; set; }

    public long Loses { get; set; }

    public double WinRate { get; set; }

    public int Rank { get; set; }

    public long TotalPoints { get; set; }

    public long SpotPoints { get; set; }

    public long ClassPoints { get; set; }

    public uint FavouriteMsId { get; set; }
}

public class PortalClassRankRow
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int ClassId { get; set; }

    public int Grade { get; set; }

    public double Rate { get; set; }

    public int Rank { get; set; }

    public long Points { get; set; }

    public long Wins { get; set; }

    public long Loses { get; set; }

    public double WinRate { get; set; }
}

public class PortalGroupRankRow
{
    public int GroupId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int MemberCount { get; set; }

    public long Wins { get; set; }

    public long Loses { get; set; }

    public double WinRate { get; set; }

    public long Points { get; set; }

    public uint EmblemBaseId { get; set; }

    public uint EmblemPartsId { get; set; }

    public uint EmblemEffectId { get; set; }

    public int Rank { get; set; }
}

public class PortalMsMasteryRankRow
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint MstMobileSuitId { get; set; }

    public uint UsedCount { get; set; }

    public uint PlayerLevel { get; set; }

    public uint BadgeId { get; set; }

    public int Rank { get; set; }
}

public class PortalRouteScoreRankRow
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint BestScore { get; set; }

    public uint ClearCount { get; set; }

    public int Rank { get; set; }
}

public class PortalRouteTimeRankRow
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint BestTimeSeconds { get; set; }

    public uint ClearCount { get; set; }

    public int Rank { get; set; }
}
