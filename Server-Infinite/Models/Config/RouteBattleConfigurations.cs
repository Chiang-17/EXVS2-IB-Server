
namespace ServerInfinite.Models.Config;

/// <summary>
/// Values sent in Response.LoadGameData fields 21-36 / 38 (vsac29 protocol).
/// The game client applies the badge (route battle level) rules itself; the server only
/// distributes these parameters. Defaults are placeholders and can be overridden in
/// Configurations/server.json -> CardServerConfig.GameConfigurations.RouteBattleConfigurations.
/// </summary>
public class RouteBattleConfigurations
{
    public uint VsPlayerLevelPoint { get; set; } = 10u;

    public uint CpuPlayerLevelPoint { get; set; } = 5u;

    public uint ClassWinBadgePoint { get; set; } = 20u;

    public int ClassLoseBadgePoint { get; set; } = -10;

    public uint ClassWinBadgeBonus1 { get; set; } = 5u;

    public int ClassWinBadgeBonus2 { get; set; } = 10;

    public uint ClassLoseBadgeBonus { get; set; } = 5u;

    public uint RootWinBadgePoint1 { get; set; } = 10u;

    public uint RootWinBadgePoint2 { get; set; } = 20u;

    public uint RootWinBadgePoint3 { get; set; } = 30u;

    public uint RootWinBadgePoint4 { get; set; } = 40u;

    public int RootLoseBadgePoint { get; set; } = -5;

    public uint RootDifficultyBadgeBonus1 { get; set; } = 0u;

    public uint RootDifficultyBadgeBonus2 { get; set; } = 5u;

    public uint RootDifficultyBadgeBonus3 { get; set; } = 10u;

    public uint RootPatternId { get; set; } = 1u;

    public bool GpuHealthCheckReportAvailableFlag { get; set; }

    // ===== Badge persistence =====
    // The game decides badge up/down and reports the resulting badge_id in
    // SaveVsmOnResult.result.badge_id (19) and SaveUserPlayResearchData.badge_id (6).
    // obtained_badge_point (SaveVscResult 25 / SaveVsmOnResult 69) is accumulated into BadgeExp.

    /// <summary>When the reported badge_id differs from the stored one, reset BadgeExp
    /// (mirrors LoadGameData.BadgeExpTable up_default_exp / down_default_exp).</summary>
    public bool ResetBadgeExpOnChange { get; set; } = true;

    /// <summary>BadgeExp after a badge rank up (badge_id increased).</summary>
    public int BadgeUpDefaultExp { get; set; }

    /// <summary>BadgeExp after a badge rank down (badge_id decreased).</summary>
    public int BadgeDownDefaultExp { get; set; }

    /// <summary>Also take badge_id from SaveUserPlayResearchData (sent for every play, incl. route battle).</summary>
    public bool BadgeIdFromResearchData { get; set; } = true;

    /// <summary>Default save_data_url returned in LoadCard.save_data_info when none stored.</summary>
    public string SaveDataUrl { get; set; } = string.Empty;

    // ===== Route battle start parameters =====
    // 官方服务在刷卡时下发 save_data_info 作为「本局参数」（pattern / 难度 / 初始战力槽 / 僚机机体）。
    // 游戏协议里没有单独的 partner 字段，mst_mobile_suit_id 即 CPU 僚机机体（玩家机体由机台本地选择）。

    /// <summary>没有续关数据时是否也下发 save_data_info（用于把网页设置的僚机带进机台）。</summary>
    public bool SendStartSaveDataInfo { get; set; } = false;

    /// <summary>新开一局时下发的 stage_num（0 = 尚未通关任何关卡，机台据此走新规开局）。</summary>
    public uint StartStageNum { get; set; } = 0u;

    /// <summary>新开一局时下发的 pattern_id。</summary>
    public uint StartPatternId { get; set; } = 1u;

    /// <summary>新开一局时下发的难度。</summary>
    public uint StartDifficulty { get; set; } = 1u;

    /// <summary>新开一局时下发的最大战力槽。</summary>
    public uint StartMaxGauge { get; set; } = 11000u;

    /// <summary>新开一局时下发的当前战力槽。</summary>
    public uint StartCurrentGauge { get; set; } = 11000u;
}
