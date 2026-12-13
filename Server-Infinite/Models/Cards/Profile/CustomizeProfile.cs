using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebUIInfinite.Shared.Dto.Common;

namespace ServerInfinite.Models.Cards.Profile;

using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

[Table("exvs2ob_customize_profile")]
[Index(nameof(Id))]
[Index(nameof(CardId))]
public class CustomizeProfile : BaseEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; }
    
    [Required]
    public int CardId { get; set; }

    [Required]
    public uint DefaultGaugeDesignId { get; set; } = 0;
    
    public string DefaultBgmSettings { get; set; } = string.Empty;
    
    [Required]
    public uint DefaultBgmPlayMethod { get; set; } = 0;
    
    [Required]
    public string StageRandoms { get; set; } = string.Empty;

    // Client-aligned new field (LoadCard.MobileUserGroup.CustomizeGroup tag 5, required bool).
    // When true the client restricts BGM playback to safe-mode tracks only.
    [Required]
    public bool BgmSafeMode { get; set; } = false;

    public string? ReplaySettingsJson { get; set; }

    public static ReplaySettings ReadReplaySettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try
        {
            var settings = JsonSerializer.Deserialize<ReplaySettings>(json);
            return settings is { IsValid: true } ? settings : new();
        }
        catch (JsonException)
        {
            // A damaged optional setting must not block card editing or LM login.
            return new();
        }
    }

    public virtual CardProfile CardProfile { get; set; } = null!;
}
