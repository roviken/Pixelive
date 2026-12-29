# Phase 03 — 雪球大战（Snowball Battle）协议与配置设计

关联 Issue：`#18`–`#24`。本阶段在**不修改**圣诞小镇 `world` 房间核心行为的前提下，新增独立竞技房间 `battle`（`BattleRoom`）。

竞技场布局、Bot 路线、美术交接与实测要求见 [Snowbell Arena 场景与验收](SNOWBELL_ARENA.md)。

## 1. 模块结构

- `server/arena_config.ts`：集中管理全部可配置数值（人数、时长、生命值、雪球容量/恢复/冷却/弹速/射程/伤害、复活与无敌时间、补给权重与刷新间隔、积分规则、地图障碍与出生点）。
- `server/controller.ts`：统一战斗控制接口 `ICombatController` 与观察快照 `BattleObservation`、行为联合类型 `BattleAction`，供真人、未来 Bot 与 AI Agent 共用同一校验入口（本阶段不接正式 Bot 或大模型）。
- `server/arena.ts`：`BattleEngine`（纯权威模拟与状态机）及 `BattleRoom`（Colyseus 房间包装，`20Hz` deadline 调度）。
- `server/world.ts`：仅新增 `server.define("battle", BattleRoom)`，小镇 `world` 房间保持 100% 向后兼容。

## 2. 比赛状态机

`waiting` → `countdown` → `playing` → `results` →（全体 `rematch` 或结算超时回到 `waiting` / `countdown`）

- 人数范围：`minPlayers = 2`，`maxPlayers = 8`。
- `waiting`：至少 2 人且全部 `ready` 立即进入 `countdown`（5s）；否则在 `waitAutoStartMs`（15s）后自动开始倒计时。
- `playing`：比赛时长 `90s`；掉线导致存活人数 `< 2` 时安全转入 `results`（原因 `insufficient_players`），不会崩溃。
- `results`：展示 `8s` 结算与榜单；全部玩家发送 `rematch` 可立即进入下一轮。

## 3. 消息契约（`battle` 房间）

| 方向 | 类型 | 载荷 | 说明 |
|---|---|---|---|
| `C -> S` | `move` | `"dx,dy"`（`-1\|0\|1`） | 与小镇一致，租约 `350ms` |
| `C -> S` | `throw` | `{ dx, dy, seq? }` | 服务端归一化方向并校验冷却、弹药、存活与阶段 |
| `C -> S` | `setReady` | `{ ready: boolean }` | `waiting`/`countdown` 阶段准备或取消 |
| `C -> S` | `rematch` | `{}` | `results` 阶段请求再次匹配 |
| `S -> C` | `battle` | JSON 字符串 `BattleSnapshot` | 每 `50ms`（20Hz）权威广播玩家/雪球/补给/排行榜/倒计时 |
| `S -> C` | `battleEvent` | `BattleEvent` | 离散事件：`matchStart` / `matchEnd` / `throw` / `hit` / `shieldBreak` / `ko` / `respawn` / `powerupSpawn` / `powerupPickup` |

## 4. 默认可配置数值（`ARENA_CONFIG`）

| 参数 | 默认值 | 说明 |
|---|---|---|
| `minPlayers` / `maxPlayers` | `2` / `8` | 支持 2–8 人比赛 |
| `countdownMs` / `matchDurationMs` / `resultsDurationMs` | `5000` / `90000` / `8000` | 倒计时 / 单局 / 结算时长 |
| `maxHp` / `snowballDamage` | `3` / `1` | 生命值与单发伤害 |
| `respawnMs` / `invulnAfterRespawnMs` | `3000` / `1500` | 击倒复活时间与复活无敌 |
| `maxAmmo` / `ammoRegenMs` | `5` / `1800` | 最大雪球数与自动恢复间隔 |
| `throwCooldownMs` / `snowballSpeedPerMs` / `snowballMaxRange` | `450` / `0.016` / `14` | 投掷冷却、弹速、最大射程 |
| `powerupSpawnIntervalMs` / `maxActivePowerups` | `10000` / `3` | 随机补给刷新间隔与场上上限 |
| 补给类型 | `ammo_pack` / `ice_shield` / `rapid_snow` / `medkit` | 补满弹药 / 护盾挡 1 次 / 疾速连发 / 回 1 血 |
| 积分规则 | 命中 `+10` / 击倒 `+50` / 补给 `+5` | 实时榜单按 `score -> kos -> deaths -> seatIndex` 排序 |

## 5. 待接入项（Phase 03 后续任务）

- `#19`：雪球竞技场正式场景布局与新增特效/音效资源登记。
- `#22`：Unity 客户端竞技场场景切换、预测表现、动画/粒子/音效联动。
- `#23`：战斗 HUD、实时排行榜、结算胜负与战绩。通过小镇传送门入场后，结算面板底部只显示「返回小镇」，可点击立即返回，倒计时结束后自动返回（默认 8 秒）。
- `#24`：2–8 人真实 Win64 + WebGL 混合联机验收与 PR 复审。
