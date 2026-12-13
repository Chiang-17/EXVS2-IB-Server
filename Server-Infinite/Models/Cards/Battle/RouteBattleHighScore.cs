using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Cards.Battle;

/// <summary>
/// Route battle best records per difficulty
/// (SaveStageResult -> LoadCard.pilot_data_group.high_score_info).
/// ClearTime: smaller is better (0 = no record). ClearScore: larger is better.
/// </summary>
[Table("exvs2ob_route_battle_high_score")]
[Index(nameof(Id))]
public class RouteBattleHighScore : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    [Required]
    public uint Difficulty { get; set; }

    [Required]
    public uint ClearTime1 { get; set; }

    [Required]
    public uint ClearScore1 { get; set; }

    [Required]
    public uint ClearTime2 { get; set; }

    [Required]
    public uint ClearScore2 { get; set; }

    [Required]
    public uint ClearTime3 { get; set; }

    [Required]
    public uint ClearScore3 { get; set; }

    [Required]
    public uint TotalClearTime { get; set; }

    [Required]
    public uint TotalClearScore { get; set; }

    /// <summary>普通战累计完成次数（SaveStageResult.normal_win_num 累加）。</summary>
    public uint NormalWinNum { get; set; }

    /// <summary>精英战累计完成次数。</summary>
    public uint EliteWinNum { get; set; }

    /// <summary>BOSS 战累计完成次数。</summary>
    public uint BossWinNum { get; set; }

    /// <summary>出场次数（开新局的次数）。</summary>
    public uint PlayNum { get; set; }

    /// <summary>通关次数（final_stage_clear_flag 的次数）。</summary>
    public uint ClearNum { get; set; }

    public virtual CardProfile CardProfile { get; set; } = null!;
}
