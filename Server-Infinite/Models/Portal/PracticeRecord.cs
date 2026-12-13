using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Portal;

/// <summary>
/// プラクティス（練習モード）每个场景的结算记录，来自游戏 <c>save_practice_result</c>。
/// 同一场景不同难度分成不同行；页面取每个场景的最高分。
/// </summary>
[Table("exvs2ob_practice_scene_record")]
[Index(nameof(CardId), nameof(SceneSeq), nameof(SceneDifficulty))]
public class PracticeSceneRecord
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>场景序号（1..6，官方战绩页固定列 6 个）。</summary>
    public uint SceneSeq { get; set; }

    /// <summary>场景难度（游戏侧 scene_difficulty）。</summary>
    public uint SceneDifficulty { get; set; }

    /// <summary>该场景的历史最高分。</summary>
    public uint BestScore { get; set; }

    /// <summary>该场景的结算次数。</summary>
    public uint PlayCount { get; set; }

    /// <summary>最后一次结算的时间（游戏侧 played_at，Unix 秒）。</summary>
    public ulong LastPlayedAt { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}

/// <summary>
/// プラクティス（練習モード）的整体记录：总最高分 / 通关次数 / 全 S 通关次数。
/// 对应官方战绩页「プラクティスモード戦績」的三格。
/// </summary>
[Table("exvs2ob_practice_summary_record")]
[Index(nameof(CardId), IsUnique = true)]
public class PracticeSummaryRecord
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>课程总最高分（游戏侧 course_score 的最大值）。</summary>
    public uint TotalHighScore { get; set; }

    /// <summary>课程通关次数（course_clear_flag 为真的结算次数）。</summary>
    public uint ClearCount { get; set; }

    /// <summary>全 S 通关次数（all_s_flag 为真的结算次数）。</summary>
    public uint AllSClearCount { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
