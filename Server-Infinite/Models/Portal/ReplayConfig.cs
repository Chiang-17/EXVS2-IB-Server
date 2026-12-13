using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Portal;

/// <summary>
/// 玩家设置 → 回放设置（对应官方 LoadReplayCard.mobile_user_group.replay_config）。
/// 数据在刷卡 / 打开回放画面时下发给机台。
/// </summary>
[Table("exvs2ob_replay_config")]
[Index(nameof(CardId), IsUnique = true)]
public class ReplayConfig
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>视角1：0 玩家 / 1 队友 / 2 敌方1 / 3 敌方2。</summary>
    public uint View1 { get; set; }

    /// <summary>视角2：0 A-1玩家 / 1 A-2队友 / 2 B-1敌方1 / 3 B-2敌方2。</summary>
    public uint View2Player { get; set; }

    /// <summary>视角2 团队用（保留字段，界面暂不编辑）。</summary>
    public uint View2Team { get; set; }

    /// <summary>是否使用对战 BGM 设置的 BGM：0 不使用 / 1 使用。</summary>
    public uint UseCustomizeBgmFlag { get; set; }

    /// <summary>显示时间条：0 隐藏 / 1 显示。</summary>
    public uint Timeline { get; set; }

    /// <summary>隐藏其他玩家的用户名：0 不隐藏 / 1 隐藏。</summary>
    public uint HideName { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
