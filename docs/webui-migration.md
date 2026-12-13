# EXVS2-IB Server WebUI 官方样式迁移 —— 项目文档

> 项目：`EXVS2-IB-Server`（.NET 9 Blazor WASM + ASP.NET Core，EXVS2 无限/IB 私服）
> 目标：把自研 WebUI 逐页改造成官方（GUNDAM VS. MOBILE / Snow）的视觉与交互
> 本文档记录：项目结构、环境、迁移方法论、已完成/未完成清单、验证流程、已知坑

---

## 1. 这是什么

游戏《機動戦士ガンダム EXVS2 无限/IB》私服的服务端 + 网页控制台。
网页端（WebUI）本来用 MudBlazor 组件堆出来，和官方街机/手游的界面差得很远。
这次工作就是**一页一页把 WebUI 换成官方那套 UI**：官方 CSS 类、官方图片资源、官方信息层级。

参考对象：
- 官方手机页（真机截图/网页）
- 本地另存的 Snow 站（`server-another`，28083），用于逐页对照

---

## 2. 仓库与目录

| 路径 | 作用 |
|---|---|
| `F:\C#\EXVS2-IB-Server` | git 仓库（提交存档用，镜像自开发副本） |
| `F:\C#\EXVS2-IB-Server-O` | **开发副本**，日常改这里 |
| `F:\C#\Server-Bandai` | 脚本/截图/备份（不是 git 仓库） |

关键工程：

```
WebUIInfinite/Client/            Blazor WASM 前端
  Pages/                         路由页（26 个 @page）
  Pages/Components/              页面内组件（Official*、Customize*、View*）
  Pages/Dialogs/                 弹窗（仍多为 MudDialog 壳）
  Shared/MainLayout.razor        全站外壳
  wwwroot/css/                   official.css（官方样式） + site-nav.css（贴纸专用）
  wwwroot/images/                图片资源（不进 git，单独打包）
  wwwroot/data/                  JSON 静态数据（机体、BGM、称号等）
WebUIInfinite/Shared/            DTO、资源字符串（6 个 Resource*.resx）
Server-Infinite/                 ASP.NET Core 后端（Controllers/Handlers/Migrations）
```

数据流：`Filler`（拉数据）/ `Saver`（存数据）→ `CustomizeCardContext` / `ViewCardContext` → 页面与组件渲染。

---

## 3. 环境

| 项目 | 值 |
|---|---|
| 开发实例 | `-O\Server-Infinite\bin\Debug\net9.0-windows\win-x64\Server-Infinite.exe`，`ASPNETCORE_ENVIRONMENT=Development`，**28080** |
| Snow 参考实例 | `-O\server-another\Server-Infinite.exe`，**28083** |
| 测试账号 | `ChipId=MMIYon` / `AccessCode=R0ckmanonline`（風と光の歌） |
| 数据库 | `-O\...\win-x64\ServerInfinite.db`，EF 迁移启动时自动应用 |
| 截图 | `F:\C#\Server-Bandai\tools\cdp-shot.ps1`（默认 9333，冲突用 `-Port 9444`）、`cdp-attach.ps1` |
| 截图归档 | `F:\C#\Server-Bandai\preview\snow-migration\` |

### 3.1 构建与重启（顺序不能错）

```powershell
Get-Process Server-Infinite | ? { $_.Path -like "*EXVS2-IB-Server-O\Server-Infinite\bin*" } | Stop-Process -Force
cd F:\C#\EXVS2-IB-Server-O\WebUIInfinite\Client; dotnet build -c Debug
cd F:\C#\EXVS2-IB-Server-O\Server-Infinite;      dotnet build -c Debug
$env:ASPNETCORE_ENVIRONMENT="Development"
cd F:\C#\EXVS2-IB-Server-O\Server-Infinite\bin\Debug\net9.0-windows\win-x64
Start-Process .\Server-Infinite.exe -WorkingDirectory (Get-Location) -WindowStyle Hidden
```

顺序原因：Client 构建产物要由 Server 构建刷新静态资源清单，否则 `blazor.webassembly.js` / 新图片 404。

### 3.2 截图验证

```powershell
powershell -File F:\C#\Server-Bandai\tools\cdp-shot.ps1 `
  -Port 9444 `
  -Url "http://127.0.0.1:28080/Cards/Customize/MMIYon/mssticker?ms=244" `
  -Out "$env:TEMP\shot.png" -Width 900 -Height 700 -WaitSeconds 18 `
  -AccessCode "R0ckmanonline" -Culture "zh-Hans" `
  -EvalAfter "JSON.stringify({...DOM 断言...})"
```

常用参数：`-PreJs`（页面加载后注入脚本，可点按钮/切页签）、`-PreJsWait`（等待秒数）、`-ShowErrors`。

---

## 4. 迁移方法论

### 4.1 一页的改造步骤

1. **找入口**：`Index.razor`（首页菜单）→ `Cards/Customize` / `Cards/ViewDetail` / `Records` 等；路由在 `Go.razor` 做映射。
2. **找落点**：路由页通常只做数据加载，内容在 `CustomizeCardSection.razor` / `ViewCardSection.razor` 里按 section 分发到组件。
3. **对版式**：打开 Snow 对应页（28083），逐块对：标题、区块、列表项、按钮、图片位置。
4. **换骨架**：用官方 class 重写标记（见 4.2），保留数据绑定与 Saver 调用不变。
5. **补资源**：文案进 6 个 resx；图片按 4.3 的约定路径。
6. **验证**：编译 → 重启 → 截图 → DOM 断言 → 交互（保存后回读数据库）。
7. **归档**：截图存 `preview/snow-migration/NNN-说明.png`。

### 4.2 官方标记约定

```razor
<h2><p class="header-title"><span class="category-icon2 xxx"></span>@localizer["s_xxx"]</p></h2>

<div class="box">
    <h3><p class="col-stand fw-b">区块标题</p></h3>
    <ul>
        <li class="item pa-m">内容</li>
        <li class="item"><a href="…" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">列表项</p></a></li>
    </ul>
</div>
```

| 用途 | class |
|---|---|
| 按钮 | `btn-base`（主）/ `btn-base denial`（次）/ `btn-base strong`（黄）/ `disabled` |
| 下拉 | `select-box > select` + `select-option` |
| 页签 | `segment-box > label(.active/.disabled)`、`sticker-tabs` |
| 输入 | `input-txt` / `text-area` |
| 徽标 | `status-badge`、`sub-caption`、`marker_selected` |
| 文本色 | `col-stand`（青）、`col-sub`（蓝绿）、`col-light`（黄）、`col-danger`（粉） |
| 布局 | `ds-fx`、`fx-va-c`、`w50/35/20`、`pa-m/s`、`mx-auto`、`ellipsis` |

### 4.3 图片路径约定

| 内容 | 路径 |
|---|---|
| 机体立绘 | `images/mobilesuit/{msId}_0.webp` |
| 机体 infocard | `images/mobilesuit/infocard/{msId}_0.webp` + `assets/infocard-*.png` 渐变罩 |
| 熟练度图标 | `images/mobilesuit/mastery/{masteryId}.webp` |
| COST | `images/common/cost/{cost}.webp` |
| 段位 | `images/class/{classId}_{grade}.webp`（未定级 `0_0.webp`） |
| 玩家等级 / 徽章 | `images/player_level/{lv}.webp`、`images/badge/{id}.webp` |
| 贴纸机体 | `images/sticker/poses/{msId}_{poseId}.webp`（缺图回退 `images/sticker/ms/…`） |
| 贴纸驾驶员 | `images/pilots/{msId}_{costumeId}.webp`；布局 C（Ex）用 `images/pilots/cut_in/…` |
| 贴纸背景/特效/边框 | `images/sticker/background`、`effect/display`、`border` |
| 称号 | `images/title/texts/{textId}.webp` |

### 4.4 数据与本地化

- 拉数据：`/ui/card/getBasicDisplayProfile/{accessCode}/{chipId}`、`/ui/card/getBattleSummary/{accessCode}`、`/ui/player-level/…`、`/ui/team/getTeams/…`、`/ui/mobileSuit/getAllFavouriteMs/…`
- 文案：全部 `@localizer["key"]`；新 key 同时加到
  `Resource.resx`、`en-US`、`ja`、`zh-Hans`、`zh-Hant`、`zh-Hant-TW`

### 4.5 贴纸系统的特殊约定（已定型）

- 画布 960×540；背景图 840×432 居中（left 6.25% / top 10% / 87.5% × 80%）
- 布局 A/B/C 存 `ms_sticker.BasePanelId`；**C = Ex**，驾驶员自动用 `cut_in` 图与 Ex 尺寸
- 机体/驾驶员的 `clip-path` 必须与**同尺寸盒子**配套，否则形状被拉伸
- 层级：背景 → 副背景 → 边框 → 机体/驾驶员 → 特效 → 文本/标签
- 标签数值来自 `getBattleSummary`；排位标签只显示 class 图标
- 随机姿势功能已评估并**移除**（proto 无对应字段，WebUI 侧设置意义不大）

---

## 5. 进度清单

### 已完成

| 页面 | 说明 |
|---|---|
| 登录 `SingularCardLogin` | 官方风登录表单 |
| 首页 `Index` | 9 个菜单入口 |
| 账号资料 `Profile` | 完全重写：玩家卡 + 复制玩家ID + 队伍情报 |
| 基本情报 `BasicInfo` | 菜单 + 名字/快速开始/雷达/标记/称号/游戏界面（`CustomizeGeneralInfo`） |
| 个性化设置菜单 | 官方风 |
| 玩家贴纸 | 入口（18 槽）+ 编辑器 + 合成预览 + 全屏图（全新） |
| 机体服装 / 涂装 / 导航服装 | 三个组件重做 |
| BGM | `BgmPickerPanel` + 筛选弹窗 |
| 战绩 | 入口页按官方分三栏：总战绩 / 排位对战（战绩・机体别战绩・对战记录）/ 其他（店内战绩・机体别战绩・店内对战记录・路线战战绩・练习战绩）；分模式「詳細戦績」由后端按对局历史聚合；分页统一 `SnowPager` |
| 对战记录 | 已并入战绩：`/Records/Menu` 重定向；参考 Snow 重写——日列表「`2026/12/06` + `25战 19胜 76.0％`」，当天用 `BattleRecordCards`：机体图横排（`images/mobilesuit/{id}_0.webp`）+ 图下玩家名 + 独立 VS + 两侧 WIN/LOSE，无觉醒/熟练度，整卡点进 `/Records/Battle/{id}`，支持 `?mode=classmatch\|offline` |
| 练习战绩 | 按官方「プラクティスモード戦績 / 各シーン戦績」重做：总最高分 / 通关次数 / 全S次数 + 场景1~6；数据来自游戏 `save_practice_result`（`exvs2ob_practice_scene_record` / `exvs2ob_practice_summary_record`） |
| 玩家设置（原基本信息） | `BasicInfo` 改名；新增 VS 路线战设置（CPU 僚机=复用偏好机体的全机体一览（筛选/排序/分页） / EX 觉醒 / 出击选项，表 `exvs2ob_route_battle_setting`；出击选项经 load_card 的 `battle_option_1/2/3` 下发，僚机无下行字段） |
| 简讯 | 列表 + 详情 |
| 组队/社交 | `Group` 页 |

### 未完成

| 页面 | 文件 | 规模 |
|---|---|---|
| 交流消息 | `CustomizeCommunicationMessageTab.razor` | 794 行 |
| 偏好机体 | `CustomizeFavouriteMsInfo.razor` | 621 行 |
| 练习设定 | `CustomizeTrainingProfile.razor` | 277 行 |
| 手柄设置 | `CustomizeGamepad.razor` | 181 行 |
| 路线战（正文） | `RecordsRoute.razor` | 标题/返回已改，正文仍是旧版中文 |
| 段位战记录（正文） | `RecordsClassMatch.razor` | 段位图标已做，正文文案还可再整理 |
| 单场详情（正文） | `RecordBattle.razor` | 硬编码中文，未本地化 |
| 邮件 | `Mail.razor` | 178 行 |
| 排名 | `Ranking.razor` | 30 行（占位） |
| 社交入口 | `Social.razor` | 65 行 |
| CPU 三排 / 队伍标签 / 评论 | `CustomizeCpuTriadPartner`（61 处 Mud）、`CustomizeTeamTagsTab`（35）、`Inner/TeamTag`（54）、`Inner/CustomizeCommentTab`（35） | 仍是 MudBlazor |
| 参战机体一览 | `MobileSuitUsages.razor` | 官方样式与 Mud 混用 |

弹窗（`Dialogs/*`）多数仍是 MudDialog 外壳，内部版式已部分改造。

---

## 6. 已知坑

| 现象 | 原因/处理 |
|---|---|
| 页面出现多余 `}` | Razor 的 `else/if` 括号多一个会当文本渲染；改完用 DOM 文本节点扫一遍 |
| 改了没生效 | Blazor WASM 缓存，`Ctrl+F5` 强刷 |
| build 报文件占用 | 先停 `Server-Infinite` 进程 |
| 截图脚本 `chrome devtools not reachable` | 9333 端口残留，用 `-Port 9444` |
| 静态资源 404 | 构建顺序错（必须先 Client 后 Server） |
| 图片大小写 | 老资源有 `.WEBP`，Windows 不区分，部署 Linux 需注意 |
| 布局/裁切错位 | `clip-path` 百分比相对元素盒子；盒子尺寸变了形状就变 |

---

## 7. 提交与同步

- 开发在 `-O`，验证通过后再镜像到 git 仓库：`python F:\C#\Server-Bandai\tools\mirror_to_git.py --apply`，并手工复制 `wwwroot/css/*.css`
- git 仓库 `bb150ab` 是「贴纸 + 账号资料」存档点
- 图片不进仓库（`wwwroot/images` 被 ignore），另行打包
- 当前状态：**暂停自动同步**，只在 `-O` 改，等明确指示再同步
