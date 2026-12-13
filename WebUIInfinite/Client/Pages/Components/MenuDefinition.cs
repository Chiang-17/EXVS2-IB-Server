namespace WebUIInfinite.Client.Pages.Components;

/// <summary>首页 / 悬浮菜单共用的菜单项定义（图标 class 走官方的 category-icon2 雪碧图）。</summary>
public sealed record MenuEntry(string Icon, string Href, string LabelKey, bool IsTopPage = false);

public static class MenuDefinition
{
    /// <summary>首页菜单（顺序即官方首页第一行：战绩 / 玩家设置 / 客制化 / 账号资料，第二行：手柄 / 好友团队 / 排行 / 参战机体）。</summary>
    public static readonly MenuEntry[] Home =
    [
        new("result", "Go/results", "s_results"),
        new("setting", "Go/basic", "s_basic_info"),
        new("custom", "Go/customize", "s_customize"),
        new("profile", "Go/profile", "s_account"),
        new("setting", "Go/gamepad", "s_gamepad"),
        new("friend", "Social", "s_friend_group"),
        new("ranking", "Ranking", "s_ranking"),
        new("ms-type", "MobileSuits", "s_ms_fighting"),
        new("p-lv", "Go/leveldisplay", "s_level_display"),
        new("rootbattle", "Go/routebattle", "s_route_battle_menu")
    ];

    /// <summary>悬浮菜单额外的一项：トップページ（右下角）。</summary>
    public static readonly MenuEntry TopPage = new("to-top", "/", "s_top_page", true);
}
