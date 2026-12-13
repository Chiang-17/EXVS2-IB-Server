using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Portal;

/// <summary>
/// VS.ルートバトル 的出撃設定：CPU 僚機、EX バースト类型、是否使用出撃オプション。
/// 官方网页可设置（CPU僚機 / EXバーストタイプ / 出撃オプション），这里按卡片存一份。
/// </summary>
[Table("exvs2ob_route_battle_setting")]
[Index(nameof(CardId), IsUnique = true)]
public class RouteBattleSetting
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>CPU 僚机的机体 Id，0 = 未设置。</summary>
    public uint PartnerMobileSuitId { get; set; } = 0;

    /// <summary>EX バースト类型（0 = Extend，1 = Fighting，2 = Shooting）。</summary>
    public uint BurstType { get; set; } = 0;

    /// <summary>是否使用出撃オプション。</summary>
    public bool UseOptions { get; set; } = false;

    /// <summary>出撃オプション 1（0 = 未装着）。对应 load_card 的 battle_option_1。</summary>
    public uint BattleOption1 { get; set; } = 0;

    /// <summary>出撃オプション 2。</summary>
    public uint BattleOption2 { get; set; } = 0;

    /// <summary>出撃オプション 3。</summary>
    public uint BattleOption3 { get; set; } = 0;

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
