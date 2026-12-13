using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Portal;

/// <summary>
/// 网站侧团队（战队）。与游戏内的 tag_team（固定搭档）是两套概念：
/// - tag_team：游戏内 2~3 人固定小队，由游戏协议维护
/// - PortalGroup：网站上的战队，支持加入/退出/队长转让、一次性邀请码
/// </summary>
[Table("exvs2ob_portal_group")]
public class PortalGroup : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int LeaderCardId { get; set; }

    [Required]
    [MaxLength(24)]
    public string GroupName { get; set; } = string.Empty;

    /// <summary>战队介绍/招募文案。</summary>
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>队伍徽章素材 id（对应 original-assets/images/group/Parts）。</summary>
    public uint EmblemBaseId { get; set; } = 0;

    public uint EmblemPartsId { get; set; } = 0;

    public uint EmblemEffectId { get; set; } = 0;

    /// <summary>队伍颜色/底板 id。</summary>
    public uint PlateId { get; set; } = 1;

    /// <summary>招募中（对外可见、可申请加入）。</summary>
    public bool Recruiting { get; set; } = true;

    public ICollection<PortalGroupMember> Members { get; set; } = new List<PortalGroupMember>();
}

/// <summary>战队成员。一个卡片同一时间只能属于一个战队。</summary>
[Table("exvs2ob_portal_group_member")]
[Index(nameof(CardId), IsUnique = true)]
[Index(nameof(GroupId))]
public class PortalGroupMember : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int GroupId { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>成员在战队里的显示名（默认取卡片名）。</summary>
    [MaxLength(24)]
    public string TagName { get; set; } = string.Empty;

    /// <summary>成员身份：0 = 普通成员，1 = 队长，2 = 副队长。</summary>
    public uint Role { get; set; } = 0;

    public PortalGroup Group { get; set; } = null!;
}

/// <summary>网站好友关系。RequesterCardId 发起申请，Status 0 = 待接受，1 = 已接受。</summary>
[Table("exvs2ob_portal_friend")]
[Index(nameof(RequesterCardId), nameof(TargetCardId), IsUnique = true)]
[Index(nameof(TargetCardId))]
public class PortalFriend : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int RequesterCardId { get; set; }

    [Required]
    public int TargetCardId { get; set; }

    /// <summary>0 = 待接受，1 = 已接受。</summary>
    public uint Status { get; set; } = 0;
}

/// <summary>网站站内信（目前用于战队事件通知）。</summary>
[Table("exvs2ob_portal_mail")]
[Index(nameof(CardId), nameof(IsRead))]
public class PortalMail : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int CardId { get; set; }

    /// <summary>邮件类型：group（战队）/ system（系统）。</summary>
    [Required]
    [MaxLength(16)]
    public string Kind { get; set; } = "system";

    [Required]
    [MaxLength(60)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Body { get; set; } = string.Empty;

    public bool IsRead { get; set; } = false;

    /// <summary>关联的战队 id（kind = group 时有效）。</summary>
    public int RelatedGroupId { get; set; } = 0;

    /// <summary>附件（JSON 数组，预留）。</summary>
    [MaxLength(500)]
    public string Items { get; set; } = "[]";
}

/// <summary>一次性邀请码（好友码 / 战队码），24 小时有效，使用后作废。</summary>
[Table("exvs2ob_portal_token")]
[Index(nameof(Token), IsUnique = true)]
public class PortalToken : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    /// <summary>码值（大写字母数字）。</summary>
    [Required]
    [MaxLength(32)]
    public string Token { get; set; } = string.Empty;

    /// <summary>类型：partner（好友）/ group（战队邀请）。</summary>
    [Required]
    [MaxLength(16)]
    public string Kind { get; set; } = "partner";

    [Required]
    public int OwnerCardId { get; set; }

    /// <summary>group 类型时为目标战队 id。</summary>
    public int GroupId { get; set; } = 0;

    public bool Used { get; set; } = false;

    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24);
}
