namespace WebUIInfinite.Shared.Dto.Response;

/// <summary>
/// 单一对战模式的胜负统计（店内单人 / 店内组队 / 排位单人 / 排位组队）。
/// </summary>
public class BattleModeRecord
{
    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public uint LoseCount { get; set; } = 0;

    /// <summary>胜率（百分比，0~100，保留两位小数）。</summary>
    public double WinRate => BattleCount == 0 ? 0 : Math.Round(100d * WinCount / BattleCount, 2);
}

/// <summary>
/// 排位（クラスマッチ）单人 / 组队的段位信息，用于战绩页的段位牌、GRADE 与 RATE 展示。
/// </summary>
public class ClassMatchRecordInfo
{
    /// <summary>大段：0 = 未定级，1..4 对应大段（Pilot / Valiant / Ace / Over）。</summary>
    public uint ClassId { get; set; } = 0;

    /// <summary>大段内 GRADE：10 最低，1 最高，11 表示 ∞。</summary>
    public int Grade { get; set; } = 10;

    /// <summary>当前 RATE。</summary>
    public float Rate { get; set; } = 0;

    public uint MaxPosition { get; set; } = 0;

    /// <summary>0 = 无变化，1 = 升段，2 = 降段。</summary>
    public uint ClassChangeStatus { get; set; } = 0;

    /// <summary>本周（赛季周）排位对战场数，官方页面「週間」一栏使用。</summary>
    public uint WeeklyBattleCount { get; set; } = 0;

    /// <summary>本周（赛季周）排位胜场。</summary>
    public uint WeeklyWinCount { get; set; } = 0;

    public double WeeklyWinRate =>
        WeeklyBattleCount == 0 ? 0 : Math.Round(100d * WeeklyWinCount / WeeklyBattleCount, 2);
}

/// <summary>
/// 按 EX 觉醒种类统计的对战数，用于「EXバースト選択割合」环形图。
/// </summary>
public class BurstBattleRecord
{
    /// <summary>0 = Extend，1 = Fighting，2 = Shooting。</summary>
    public uint BurstType { get; set; } = 0;

    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;

    public double WinRate => BattleCount == 0 ? 0 : Math.Round(100d * WinCount / BattleCount, 2);
}

/// <summary>
/// 卡片级别的累计战斗明细（对应 exvs2ob_player_battle_statistic）。
/// </summary>
public class PlayerBattleStatisticRecord
{
    public uint GivenDamage { get; set; } = 0;

    /// <summary>击破敌机总数（「敵撃破数」）。</summary>
    public uint EnemyDefeatedCount { get; set; } = 0;

    /// <summary>十连胜达成次数（「10連勝達成回数」）。</summary>
    public uint TenConsecutiveWinCount { get; set; } = 0;

    /// <summary>无伤对战场数（「ノーダメージバトル」）。</summary>
    public uint NoDamageBattleCount { get; set; } = 0;

    public uint ExBurstDamage { get; set; } = 0;
}

/// <summary>
/// 分模式（店内 / 排位）的累计明细，按 <c>exvs2ob_battle_history</c> 现算，
/// 对应官方战绩页的「詳細戦績」六项。
/// </summary>
public class BattleModeStatistics
{
    /// <summary>击破敌机总数（敌机被击坠数合计）。</summary>
    public uint EnemyDefeated { get; set; } = 0;

    /// <summary>被击破数（自己被打倒的次数合计）。</summary>
    public uint EnemyLost { get; set; } = 0;

    /// <summary>无伤场数。</summary>
    public uint NoDamageBattle { get; set; } = 0;

    /// <summary>全机体击破场数。</summary>
    public uint AllDestroyBattle { get; set; } = 0;

    /// <summary>完胜场数。</summary>
    public uint PerfectBattle { get; set; } = 0;

    /// <summary>十连胜达成次数（按对局记录里的连胜计数推算）。</summary>
    public uint TenConsecutiveWin { get; set; } = 0;
}

/// <summary>
/// 单个机体在本卡上的累计战绩与熟练度。
/// </summary>
public class MobileSuitBattleRecord
{
    public uint MstMobileSuitId { get; set; } = 0;
    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public uint LoseCount { get; set; } = 0;

    /// <summary>熟练度点数（等价于该机体的使用回数）。</summary>
    public uint MasteryPoint { get; set; } = 0;

    /// <summary>胜率（百分比，0~100，保留两位小数）。</summary>
    public double WinRate => BattleCount == 0 ? 0 : Math.Round(100d * WinCount / BattleCount, 2);

    // ---- 以下为该机体的累计明细（exvs2ob_ms_pvp_stat），缺失时保持 0 ----

    public uint GivenDamage { get; set; } = 0;

    /// <summary>该机体的击破敌机总数。</summary>
    public uint EnemyDefeatedCount { get; set; } = 0;

    /// <summary>该机体的无伤对战场数。</summary>
    public uint NoDamageBattleCount { get; set; } = 0;

    /// <summary>该机体的十连胜达成次数。</summary>
    public uint TenConsecutiveWinCount { get; set; } = 0;

    public uint ExBurstDamage { get; set; } = 0;
}

/// <summary>
/// 战绩页所需的全部汇总数据。
/// </summary>
public class CardBattleSummary
{
    /// <summary>卡片 Id，0 表示没有找到对应卡片。</summary>
    public int CardId { get; set; } = 0;

    /// <summary>全部对战模式的合计胜负（exvs2ob_battle_win_loss_record.Total）。</summary>
    public BattleModeRecord Total { get; set; } = new();

    public BattleModeRecord OfflineSolo { get; set; } = new();
    public BattleModeRecord OfflineTeam { get; set; } = new();
    public BattleModeRecord ClassMatchSolo { get; set; } = new();
    public BattleModeRecord ClassMatchTeam { get; set; } = new();

    /// <summary>エクバフェス（Fes）胜负。</summary>
    public BattleModeRecord Fes { get; set; } = new();

    /// <summary>自由对战（Free）胜负。</summary>
    public BattleModeRecord Free { get; set; } = new();

    /// <summary>排位单人段位，未定级时 ClassId = 0。</summary>
    public ClassMatchRecordInfo? SoloClass { get; set; }

    /// <summary>排位组队段位，未定级时 ClassId = 0。</summary>
    public ClassMatchRecordInfo? TeamClass { get; set; }

    /// <summary>按觉醒种类统计的对战数（Extend / Fighting / Shooting）。</summary>
    public List<BurstBattleRecord> Bursts { get; set; } = new();

    /// <summary>卡片级别累计明细。</summary>
    public PlayerBattleStatisticRecord Statistics { get; set; } = new();

    /// <summary>店内对战（Offline*）的累计明细。</summary>
    public BattleModeStatistics OfflineStatistics { get; set; } = new();

    /// <summary>排位对战（ClassMatch*）的累计明细。</summary>
    public BattleModeStatistics ClassMatchStatistics { get; set; } = new();

    /// <summary>使用过的机体，按对战场数、熟练度降序。</summary>
    public List<MobileSuitBattleRecord> MobileSuits { get; set; } = new();
}
