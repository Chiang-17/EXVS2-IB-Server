namespace WebUIInfinite.Client.Models;

/// <summary>与后端 PortalResult&lt;T&gt; 对应的统一返回包。</summary>
public class PortalResult<T>
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public T? Data { get; set; }
}

public class BattleDayView
{
    public string Date { get; set; } = string.Empty;

    public int Battles { get; set; }

    public int Wins { get; set; }

    public int Loses { get; set; }
}

public class BattleDayItemView
{
    public int BattleHistoryId { get; set; }

    public ulong PlayedAt { get; set; }

    public string BattleMode { get; set; } = string.Empty;

    public bool IsWin { get; set; }

    public uint Score { get; set; }

    public uint ElapsedSeconds { get; set; }
}

public class BattlePlayerView
{
    public int CardId { get; set; }

    public string ChipId { get; set; } = string.Empty;

    public string PlayerName { get; set; } = string.Empty;

    public uint ClassId { get; set; }

    public uint PrestigeId { get; set; }

    public uint LevelId { get; set; }

    public uint MobileSuitId { get; set; }

    public uint SkinId { get; set; }

    public uint Mastery { get; set; }

    public uint BurstType { get; set; }

    public uint DownNum { get; set; }

    public uint KillNum { get; set; }

    public int PlayerSlot { get; set; }
}

public class BattleActionView
{
    public uint FrameTime { get; set; }

    public int CardId { get; set; }

    public int PlayerSlot { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public uint ActionType { get; set; }
}

public class BattleDetailView
{
    public int BattleHistoryId { get; set; }

    public string BattleMode { get; set; } = string.Empty;

    public bool IsWin { get; set; }

    public ulong PlayedAt { get; set; }

    public uint ElapsedSeconds { get; set; }

    public uint StageId { get; set; }

    public uint Score { get; set; }

    public uint ScoreRank { get; set; }

    public uint BurstType { get; set; }

    public uint BurstCount { get; set; }

    public uint TotalExBurstDamage { get; set; }

    public uint GivenDamage { get; set; }

    public uint TakenDamage { get; set; }

    public uint ComboGivenDamage { get; set; }

    public uint OverheatCount { get; set; }

    public uint ConsecutiveWinCount { get; set; }

    public bool NoDamageFlag { get; set; }

    public bool PerfectWinFlag { get; set; }

    public bool GreatWinFlag { get; set; }

    public bool CompleteDownFlag { get; set; }

    public bool CompleteDefeatFlag { get; set; }

    public BattlePlayerView? Self { get; set; }

    public BattlePlayerView? Ally { get; set; }

    public List<BattlePlayerView> Targets { get; set; } = new();

    public List<BattleActionView> Actions { get; set; } = new();
}

/// <summary>路线战单个难度的最佳成绩。</summary>
public class RouteRecordView
{
    public uint Difficulty { get; set; }

    public uint ClearTime1 { get; set; }

    public uint ClearScore1 { get; set; }

    public uint ClearTime2 { get; set; }

    public uint ClearScore2 { get; set; }

    public uint ClearTime3 { get; set; }

    public uint ClearScore3 { get; set; }

    public uint TotalClearTime { get; set; }

    public uint TotalClearScore { get; set; }

    public bool HasRecord { get; set; }

    public uint NormalWinNum { get; set; }

    public uint EliteWinNum { get; set; }

    public uint BossWinNum { get; set; }

    public uint PlayNum { get; set; }

    public uint ClearNum { get; set; }
}

public class ReplayConfigView
{
    public uint View1 { get; set; }

    public uint View2Player { get; set; }

    public uint UseCustomizeBgmFlag { get; set; }

    public uint Timeline { get; set; }

    public uint HideName { get; set; }
}

public class RouteProgressView
{
    public uint Difficulty { get; set; }

    public uint StageNum { get; set; }

    public uint PatternId { get; set; }

    public uint BossId1 { get; set; }

    public uint? BossId2 { get; set; }

    public uint CurrentGauge { get; set; }

    public uint MaxGauge { get; set; }

    public uint MstMobileSuitId { get; set; }

    public List<uint> CustomChipIds { get; set; } = new();
}

public class RouteRecordResult
{
    public int DifficultyCount { get; set; }

    public List<RouteRecordView> Records { get; set; } = new();

    public RouteProgressView? Progress { get; set; }
}

public class PracticeRecordView
{
    public uint CourseId { get; set; }

    public uint BestScore { get; set; }

    public uint BestTimeSeconds { get; set; }

    public uint ClearCount { get; set; }
}

public class ClassDailyView
{
    public string Date { get; set; } = string.Empty;

    public int Battles { get; set; }

    public int Wins { get; set; }

    public int Loses { get; set; }
}

public class ClassRecordView
{
    public bool Team { get; set; }

    public int ClassId { get; set; }

    public int Grade { get; set; }

    public double Rate { get; set; }

    public List<ClassDailyView> Daily { get; set; } = new();
}

/// <summary>プラクティス（練習モード）成绩：汇总 + 各场景最高分。</summary>
public class PracticeCourseView
{
    /// <summary>课程总最高分（course_score 的最大值）。</summary>
    public uint TotalHighScore { get; set; }

    /// <summary>课程通关次数（course_clear_flag）。</summary>
    public uint ClearCount { get; set; }

    /// <summary>全 S 通关次数（all_s_flag）。</summary>
    public uint AllSClearCount { get; set; }

    /// <summary>数据中出现过的场景（页面会与固定的 1~6 合并显示）。</summary>
    public List<PracticeSceneView> Scenes { get; set; } = new();
}

public class PracticeSceneView
{
    public uint SceneSeq { get; set; }

    /// <summary>该场景各难度里的最高分。</summary>
    public uint BestScore { get; set; }

    /// <summary>该场景的结算次数（含所有难度）。</summary>
    public uint PlayCount { get; set; }
}

/// <summary>VS.ルートバトル 的出撃设置。</summary>
public class RouteBattleSettingView
{
    public uint PartnerMobileSuitId { get; set; }

    public uint BurstType { get; set; }

    public bool UseOptions { get; set; }

    public uint BattleOption1 { get; set; }

    public uint BattleOption2 { get; set; }

    public uint BattleOption3 { get; set; }

    /// <summary>出撃オプション 所持点数（游戏不下发，服务端固定值）。</summary>
    public uint OwnedPoints { get; set; } = 300;
}


public class PrivacyView
{
    public string ContactQq { get; set; } = string.Empty;

    public bool OpenEmailInfo { get; set; }

    public bool OpenGroupInfo { get; set; }

    public bool OpenSkillPointInfo { get; set; }

    public bool OpenRecord { get; set; }

    public bool OpenEchelon { get; set; }

    public bool RandomStickerPose { get; set; }

    public List<uint> HiddenStickerBackgrounds { get; set; } = new();

    public List<uint> HiddenStickerEffects { get; set; } = new();

    public uint RecordDisplayMode { get; set; }

    public bool OpenFriendInfo { get; set; }
}