using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Cards.Profile;

using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

[Table("exvs2ob_player_profile")]
[Index(nameof(Id))]
[Index(nameof(CardId))]
public class PlayerProfile : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; }
    
    [Required]
    public int CardId { get; set; }
    
    [Required]
    public uint OpenRecord { get; set; } = 1;
    
    [Required]
    /// <summary>1 = open_player_level true; 0 = false. Maps to PreLoadCard <c>open_player_level</c>.</summary>
    public uint OpenEchelon { get; set; } = 0;
    
    [Required]
    public bool OpenSkillpoint { get; set; } = true;

    [Required] 
    public uint FullLoadCardCount { get; set; } = 0;
    
    [Required] 
    public bool ExTutorialDispFlag { get; set; } = false;

    // ---- 网站资料公开设置（Snow 的 profile/get + set 对应项）----

    /// <summary>对外公开联系 QQ（空串表示不公开）。</summary>
    public string ContactQq { get; set; } = string.Empty;

    /// <summary>是否公开邮箱（QQ 拼接 @qq.com）。</summary>
    public bool OpenEmailInfo { get; set; } = false;

    /// <summary>是否公开所属战队。</summary>
    public bool OpenGroupInfo { get; set; } = true;

    /// <summary>是否公开技能点信息。</summary>
    public bool OpenSkillPointInfo { get; set; } = true;

    // ---- 网站侧收纳 / 偏好 ----

    /// <summary>被收纳（隐藏）的贴纸背景 id，逗号分隔。</summary>
    public string HiddenStickerBackgrounds { get; set; } = string.Empty;

    /// <summary>被收纳（隐藏）的贴纸特效 id，逗号分隔。</summary>
    public string HiddenStickerEffects { get; set; } = string.Empty;

    /// <summary>默认贴纸是否随机姿势。</summary>
    public bool RandomStickerPose { get; set; } = false;

    /// <summary>账号资料设置 → 显示网站内的战绩：0 总战绩 / 1 排位战绩 / 2 店内战绩。</summary>
    public uint RecordDisplayMode { get; set; } = 0;

    /// <summary>账号资料设置 → 是否公开好友信息。</summary>
    public bool OpenFriendInfo { get; set; } = true;
    
    public virtual CardProfile CardProfile { get; set; } = null!;
}