using System.Text.Json;

namespace ServerInfinite.Models.Config;

public class CardServerConfig
{
    public const string CARD_SERVER_SECTION = "CardServerConfig";
    
    public bool DisableTelop { get; set; } = false;
    public uint MaxReplaySaveSlotPerPlayer { get; set; }

    public GameConfigurations GameConfigurations { get; set; } = new();

    /// <summary>领航员亲密度倍率（guest_nav_boost）。0 表示不覆盖，使用每张卡 BoostSetting.GuestNavBoost（默认 1）。</summary>
    public uint NaviFamiliarityBoost { get; set; } = 0;

    /// <summary>领航员加成剩余次数（navi_boost_remains）。0 = 关闭加成（客户端不再显示「ブースト中」）；NaviFamiliarityBoost &gt; 0 时若此处为 0 则按 9999 下发。</summary>
    public uint NaviBoostRemains { get; set; } = 0;

    /// <summary>领航员周年加成开关（guest_nav_anniv_flag）。</summary>
    public bool NaviAnniversaryFlag { get; set; } = false;

    /// <summary>是否允许在首页「导出到本地」把当前玩家数据导出为 SQLite 数据库。</summary>
    public bool EnableLocalExport { get; set; } = true;

    public override string ToString()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
        };
        var jsonString = JsonSerializer.Serialize(this, options);
        return jsonString;
    }
}