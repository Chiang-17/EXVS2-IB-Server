# 排行榜名次升降快照增补建议（备忘）

> 状态：**暂不实现（记录备忘）**  
> 日期：2026-12-13

## 背景
官方 GUNDAM VS. MOBILE（`web.vsmobile.jp/exvs2ib/ranking`）在各类排行榜条目旁会展示「上次更新名次」与「上升 / 下降 / 持平 / NEW」趋势箭头。该能力依赖服务端周期性落盘的历史名次快照，而当前 `Server-Infinite` 数据库仅保存实时战绩与累计记录，不包含历史排名快照表。

为了保持零数据库迁移与轻量化运行，当前排行榜版本**不展示升降箭头与上期名次**，仅展示实时计算的当前排名。

## 后续若需增补的推荐方案

### 1. 数据表设计（`exvs2ob_portal_ranking_snapshot`）
新增一张通用快照表，覆盖全部排行榜类型：

| 字段 | 类型 | 说明 |
|---|---|---|
| `Id` | `INTEGER PK` | 自增主键 |
| `RankingKey` | `TEXT` | 榜单标识（如 `spot:all`、`class:solo:2026-12`、`ms_rate:all:2026-12`、`group:all`） |
| `SubjectId` | `INTEGER` | 排名主体 ID（玩家 `CardId`、团队 `GroupId` 或机体 `MstMobileSuitId`） |
| `Rank` | `INTEGER` | 当次快照时的名次（1-based） |
| `ScoreValue` | `REAL` | 当次快照时的排序分值（pt / 使用率 / 耗时等） |
| `SnapshotDate` | `TEXT` | 快照批次键（如按日 `yyyy-MM-dd`） |
| `CreatedAt` | `DATETIME` | 写入时间 |

联合索引：`(RankingKey, SnapshotDate, SubjectId)`。

### 2. 定时生成策略
- 利用项目已引入的 `Quartz` 调度器，每日定时（例如 04:00）或在首次查询发现当日无快照时懒生成一次快照。
- 仅保留最近 2 个批次（昨日与今日）的快照，自动清理更早记录，避免 SQLite 体积膨胀。

### 3. 前端对比展示
- 查询排行榜时读取「上一批次快照」中的 `PreviousRank`：
  - 无历史记录 → 显示 `NEW`
  - `PreviousRank > CurrentRank` → 显示上升箭头（`↑`）与上期名次
  - `PreviousRank < CurrentRank` → 显示下降箭头（`↓`）与上期名次
  - `PreviousRank == CurrentRank` → 显示持平（`→`）
