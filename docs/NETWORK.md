# 本机协议 · Phase 03 北门传送


默认端点：`ws://127.0.0.1:2567`，使用 Colyseus SDK `joinOrCreate("world", { name, roleId, actorKind, appearance })` 或 `joinById(roomId, { name, roleId, actorKind, appearance })`。单房小镇容量为 **8 人**（`maxClients = 8`），北门至少 2 人准备即可启动组队倒计时。

> 兼容性说明：完全向后兼容 Phase 02 双人协议（`facbab3`）与客户端 `dad714d` 的字段语义及对称取消准备逻辑；新增字段均为增量扩展，旧版仅识别双人字段的客户端可直接忽略未知字段。

## 1. 入房、分席出生与离场

- `onJoin(options?: { name?: unknown, roleId?: unknown, actorKind?: unknown, appearance?: unknown })`
  - `name`：允许汉字（Unicode `\p{Script=Han}`）及 ASCII 字母、数字、下划线和连字符（`a-zA-Z0-9_-`），使用白名单正则 `/[^\p{Script=Han}a-zA-Z0-9_-]/gu` 过滤所有控制符（ASCII `0x00–0x1F`/`0x7F` 及 Unicode `\p{C}` 含零宽字符/双向覆盖符）、HTML/脚本标记字符（`<`, `>`, `"`, `'`, `&`, `/`, `\`, `;`, `` ` `` 等）、空白、标点与 Emoji（与现有白名单剥离行为对齐，如 `<script>小明</script>` 剥离标记符后截断）；按 **Unicode 码点** 截断至 12 字（`Array.from(cleaned).slice(0, 12).join("")`，不劈裂扩展区汉字 UTF-16 代理对）；非字符串或过滤后为空值时严格回退为 `"Guest-" + sessionId.slice(0, 4)`。
  - `roleId`：白名单 `["boy", "girl"]`，**允许任意多人同选**；缺失或非法值回退 `"boy"`。`boy` 对应冬野，`girl` 对应小莓。
  - `appearance`：可选紧凑串 `角色.发型.发色.帽子.发饰.眼镜.服装.背饰.鞋子.围巾`，空槽为 `-`。服务端按角色校验款式范围；角色与串首不一致、缺省或旧客户端省略该字段时，回退该角色默认搭配。发型、帽子、发饰、服装、鞋子按冬野/小莓分款；发色、眼镜、围巾、背饰为通用槽，但仍按角色体型对齐渲染。服装与鞋子允许 `-`，客户端回落基础打底（`coat_3` / `shoe_5`）。
  - `actorKind`：白名单 `["human", "bot", "agent"]`，默认/非法回退 `"human"`。三类实体共用全部容量、席位、速度、租约、碰撞、准备与地标交互规则，无任何写位置特权。
  - 满房处理：`joinById` 定向进入满房（`townCount === 8`）直接拒绝且不改变 `stateVersion`；`joinOrCreate` 在现有房间满员时自动创建新房间。
  - 小镇固定席位表：`seats: (string | null)[]` 长度恒为 `8`（`seatIndex: 0..7`）。入房分配最小空闲下标，与在场者坐标无关；**在场者 `seatIndex` 绝不重排**。
  - 8 个标准出生点（均在 `[-15.65, 15.65]` 内、距全部 8 个障碍外沿 `>= playerRadius + 0.05`、两两最小间距 `= √5 ≈ 2.236 >> 0.7`、均在北门准备区外）：

| `seatIndex` | 标准出生点 `(x, y)` | 说明 |
|---|---|---|
| `0` | `(-12.5, -9.5)` | 西南广场前排左 |
| `1` | `(-9.5, -12.5)` | 西南广场前排右 |
| `2` | `(-10.5, -7.5)` | 西南广场内侧左 |
| `3` | `(-7.5, -10.5)` | 西南广场内侧右 |
| `4` | `(-14.5, -11.5)` | 西南广场外侧左 |
| `5` | `(-11.5, -14.5)` | 西南广场外侧右 |
| `6` | `(-10.5, -10.5)` | 西南广场中轴前 |
| `7` | `(-13.5, -13.5)` | 西南广场中轴后 |

  - 防重叠落点策略：优先落位本 `seatIndex` 对应标准出生点；若与任一在场玩家距离 `< 0.7`（`2 * playerRadius`），**仅更换落点、不改 `seatIndex`**，按循环顺序扫描其余 7 个标准出生点并选取首个距全部在场者 `>= 0.7` 的空点（7 人最多占 7 点，第 8 人必有安全落点）。玩家/游客之间移动互不阻挡。
- `onLeave`
  - 立即移除该玩家、释放其 `seats[seatIndex]` 与（若持有）`readySeats[readySeatIndex]`，不设宽限期。
  - 不重排任何在场者 `seatIndex` 或 `readySeatIndex`，不撤销在场准备者的 `ready: true`，亦**不自动替补**等待中的旁观者。
  - 重新加入获得新 `sessionId` 且 `ready = false, readySeatIndex = null`。

## 2. 北门匹配

- `readySeats` 为 8 个独立槽位，`readySeatIndex` 为 0–7 或 null。进入准备区后通过 `setReady` 加入或取消，离区、离线自动释放本人的位置。
- `readyRequired = 2`。达到最少人数时 `phase` 为 `ready_complete`，`portalSeconds` 从 15 开始倒计时。新增玩家沿用当前倒计时，人数降至 2 人以下时重置。满 8 人立即传送。
- 服务端为该队伍创建私有 `portalBattle`，单播 `portalSeat`（JSON 字符串，内容为 Colyseus SeatReservation）。每个成员使用自己的预留席位进入同一房间，沿用服务端保存的昵称、角色和玩家类型。队伍到齐后自动倒计时 3 秒开赛。12 秒内未到齐则关闭该房间，返回小镇重新准备。

## 3. 消息契约

| 方向 | 类型 | 载荷 | 说明 |
|---|---|---|---|
| `C -> S` | `move` | `"dx,dy"`，正则 `/^(-?1\|0),(-?1\|0)$/` | 非法静默忽略；租约 `350ms`；建议变向即发且每 `100ms` 刷新 |
| `C -> S` | `setReady` | `{"ready": true \| false}` | 非数组对象且 `typeof ready === "boolean"`；非法静默忽略 |
| `C -> S` | `interact` | `{"landmarkId": string, "action"?: string}` | `action` 可选，限 `/^[a-zA-Z0-9_-]{1,24}$/`；单人 `500ms` 冷却；校验顺序：载荷 → 地标存在 → 冷却 → 北门优先 → 距离 |
| `C -> S` | `action` | `{"type": string, "dx"?: number, "dy"?: number, "seq"?: number}` | 仅识别 `"snowball_throw"`（其余返回 `UNKNOWN_ACTION`）；`dx`/`dy`/`seq` 若提供须为有限数；`600ms` 冷却；当前仅返回 `COMBAT_DISABLED` 存根，不生成弹道或战斗状态 |
| `S -> C`（广播） | `world` | JSON 字符串（见下文，8 人满房 `< 4096 B`；全 12 字中文昵称实测 `3402–3406 B`，距 `4096 B` 余量 `690 B`） | 每 `50ms`（20Hz deadline 调度）全量广播，静止也发 |
| `S -> C`（广播） | `landmarkInteract` | `{ playerId, name, seatIndex, landmarkId, action, at }` | `interact` 校验通过后全房广播，不改 `stateVersion`，无奖励/道具/战斗 |
| `S -> C`（单播） | `readyNotice` | `{ code: "NOT_IN_READY_ZONE" \| "READY_SEATS_FULL" }` | 区外准备或北门队伍已满时单播通知请求者 |
| `S -> C`（单播） | `actionAck` | `{ accepted, code?, type?, landmarkId?, action?, seq? }` | `interact` 与 `action` 的单播确认/拒绝回执（错误码：`COMBAT_DISABLED` / `UNKNOWN_ACTION` / `INVALID_PAYLOAD` / `UNKNOWN_LANDMARK` / `COOLDOWN` / `NORTH_GATE_PRIORITY` / `OUT_OF_RANGE`） |

### `world` 载荷结构

```json
{
  "roomId": "abc123",
  "stateVersion": 14,
  "phase": "plaza",
  "maxClients": 8,
  "townCount": 3,
  "readyCount": 1,
  "readyRequired": 2,
  "readySeats": ["sessA", null, null, null, null, null, null, null],
  "portalSeconds": 0,
  "features": { "snowballCombat": false, "aiAgents": false },
  "map": {
    "size": 32,
    "bounds": { "minX": -15.65, "maxX": 15.65, "minY": -15.65, "maxY": 15.65 },
    "outerBounds": { "minX": -16, "maxX": 16, "minY": -16, "maxY": 16 },
    "playerRadius": 0.35,
    "obstacles": [ "...8 个固定障碍（3 圆 + 5 建筑 AABB）..." ],
    "landmarks": [ "...7 个地标元数据..." ]
  },
  "readyZone": {
    "shape": "iso_band",
    "absDiffMax": 3,
    "minSum": 16,
    "maxSum": 21,
    "minX": 6.5,
    "maxX": 12,
    "minY": 6.5,
    "maxY": 12
  },
  "players": [
    {
      "id": "sessA",
      "name": "Alice",
      "seatIndex": 0,
      "roleId": "boy",
      "actorKind": "human",
      "appearance": "0.0.0.-.-.-.0.-.0.0",
      "x": 8.5,
      "y": 9.5,
      "inReadyZone": true,
      "ready": true,
      "readySeatIndex": 0
    }
  ]
}
```

## 4. 地标元数据与交互规则（`map.landmarks`）

| `id` | `kind` | 坐标 `(x, y)` | 判定规则 | 默认 `action` | 提示标签 `label` |
|---|---|---|---|---|---|
| `central_tree` | `tree` | `(0, 0)` | 距树心 `1.6 <= dist <= 3.0` | `blessing` | `查看节日祝福` |
| `cabin` | `building` | `(-10, -2)` | 距地基 AABB `[-12,-8]×[-4,0]` 外沿 `<= 1.0` | `inspect` | `暖灯木屋` |
| `gift_stall` | `building` | `(-6.5, 5)` | 距地基 AABB `[-8,-5]×[4,6]` 外沿 `<= 1.0` | `inspect` | `礼物小摊` |
| `post_office` | `building` | `(-2.5, 10)` | 距地基 AABB `[-5,0]×[8,12]` 外沿 `<= 1.0` | `inspect` | `圣诞邮局` |
| `candy_house` | `building` | `(10, -2)` | 距地基 AABB `[8,12]×[-4,0]` 外沿 `<= 1.0` | `inspect` | `糖果屋` |
| `coffee_shop` | `building` | `(-2, -10)` | 距地基 AABB `[-4,0]×[-12,-8]` 外沿 `<= 1.0` | `inspect` | `咖啡屋` |
| `north_gate` | `gate` | `(12, 12)` | 处于 `readyZone` 内或距 `(12,12) <= 3.0` | `inspect` | `北门准备区` |

- **北门优先**：当玩家处于北门准备区内（`inReadyZone === true`）时，尝试交互除 `north_gate` 外的任何地标均返回 `NORTH_GATE_PRIORITY`，不与北门准备按钮冲突。
- 交互结果仅作氛围展示（无奖励、本地可关闭），不修改 `stateVersion`。

## 5. 32×32 坐标、通行路线与 20Hz Deadline 调度

- 地图尺寸 `32×32`（外沿 `±16`，圆心有效边界 `±15.65`，`playerRadius = 0.35`），等距投影 `u = (x - y) / 2`、`v = (x + y) / 4`。
- 移动推进：`dt <= 100ms` 钳制，速度 `0.004` 格/ms（`4` 格/s），斜向归一化，3 次碰撞滑行迭代。
- 通行路线（已用几何与联机断言验证）：
  - 左路：`(-5, -1) → (-1, 3) → (8.5, 9.5)`，沿 `(+3, +3)` 穿北门至 `(11.5, 12.5)` 再前行 `(+1, +1)` 至 `(12.5, 13.5)`；最小树心距 `≈ 2.828 >= 2.82`。
  - 右路：`(-1, -5) → (3, -1) → (9.5, 8.5)`，沿 `(+3, +3)` 穿北门至 `(12.5, 11.5)` 再前行 `(+1, +1)` 至 `(13.5, 12.5)`；最小树心距 `≈ 2.828 >= 2.82`。
- **20Hz 无补发 Deadline 调度器（整合 `4819923`）**：
  - `server/plaza.ts` 导出 `MIN_TICK_DELAY_MS = 25`、`computeNextTickSchedule`、`createTickScheduler`（基于 `performance.now()` 与单次 `setTimeout`）。
  - 稳态相位锁定 `nextDeadline += 50`，在 Windows 默认 `15.625ms` 系统时钟粒度下自动呈现 `[46.875ms × 4, 62.5ms × 1]` 周期，均值稳定在 **~20.0 Hz**，不改 OS 系统定时器、不忙等。
  - 卡顿保护：落后 `>= 50ms` 时重锚定 `nextDeadline = now + 50` 丢弃积压，`delayMs >= 25ms` 杜绝突发补发帧，`dtMs <= 100ms`。
  - 生命周期：`World.onDispose()` 调用 `tickScheduler.stop()` 立即 `clearTimeout` 停止调度。

## 6. 客户端提示

北门准备区内点击准备按钮或按 E 切换准备，已准备玩家头顶显示标记。区外隐藏准备按钮，E 继续用于地标。小镇连接在战斗期间保留。

## 7. 预留扩展接口（`server/plaza.ts`，零外部依赖）

供后续 Bot 控制器、独立 AI Agent Runtime 与雪球战斗模块直接复用（当前不接大模型、不开启战斗）：

- `ActorKind`：`"human" | "bot" | "agent"`
- `ActorObservation`：`{ self: PublicPlayer; snapshot: WorldSnapshot; now: number }`
- `IActorController`：`{ readonly actorKind: ActorKind; decideMove(observation): { dx, dy } | null; decideAction?(observation): ActionCommand | null }`
- `SnowballActionStub`：`{ type: "snowball_throw"; dx?: number; dy?: number; seq?: number }`
- `ActionCommand`：`SnowballActionStub | interact | setReady`
- `ActionAck` / `ActionAckCode`、`LandmarkDef`、`ReadyNotice` / `ReadyNoticeCode`

## 8. 测试与验证

- 服务端监听：`HOST`（默认 `127.0.0.1`）、`PORT`（默认 `2567`）。
- 单元测试与 8 端功能烟测：`npm ci` → `npm run build` → `PORT=2581 npm start` → 另终端 `PORT=2581 npm test`（覆盖纯逻辑单测、`tick_regression.mjs` 与 8 连接联机烟测）。
- 8 连接 60s 静止 + 60s 并发移动压测：`PORT=2581 node bench_8p_60s.mjs`。

本地开发仅绑定回环地址；公网部署前需配置 HTTPS/WSS、来源校验、鉴权与限流。

## Snowbell Arena 地图版本

`battle` 房间的 JSON 快照包含 `config.arenaSize` 与 `config.mapRevision`。地图版本由 `server/snowbell_arena.json` 计算，Unity Editor 将同一版本固化到现场使用的 Prefab。联机出现版本不一致时，Unity 退出该房间并提示更新。需同步重建客户端地图和服务端。控制器的观察快照同时提供地图边界、角色半径、出生位置、补给候选点及障碍物，以便客户端或控制器构建可达区。

## 小镇聊天 agentTalk

PointPreview 客户端只提供大厅聊天，发送时 to 固定为空字符串，忽略私聊，操作错误仍通过临时提示显示。服务端保留旧版投递能力以兼容已有客户端。大厅在本地保留最近 200 条消息，退出小镇后清空。

客户端向 world 发送对象 `{to,text,address?}`。大厅可选 address 为点选对象的 sessionId，服务端验证对象并补充 target 昵称。该消息仍对全镇真人公开，只有选中的 Agent 接受指令，可跨越普通招呼的 5 格范围。目标失效时返回提示，不转普通发言。仅空字符串 to 表示大厅，其他字符串指定同房间 sessionId 私聊。服务端从连接确定发送者、昵称和频道，禁止自发自收、Bot 参与或伪造系统消息。每个发送者间隔至少 500 毫秒，文本最多 60 个 Unicode 码点，过滤控制字符和格式字符。

服务端发出 JSON 字符串 `{channel,from,name,to,address?,target?,text}`。hall 对同镇真人广播，附近 5 格内的 Agent 可收到真人大厅消息。private 只发给目标及发送方真人。真人相互私聊不限距离，与 Agent 私聊须在 5 格内。目标无效时返回 system 提示，不降级广播。系统频道也收集客户端通知。气泡为本地 UI，继承消息投递范围。服务端无历史记录，当前本地试玩未启用生产身份认证。

在独立本机服务上运行 node server/chat_smoke.mjs 测试大厅、私聊隔离、无效收件人及频道防伪。可用 PORT 指定测试端口。
