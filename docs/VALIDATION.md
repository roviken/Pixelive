# Phase 01 本机验收记录

2026-12-25，Windows，开发分支 dev/phase-01，基线 ebf9f9b。按 [本地说明](../README.md) 复现。以下结果仅覆盖本机开发构建。

## 版本依据

- [Unity 6000.3.28f1 发布页](https://unity.com/releases/editor/whats-new/6000.3.28f1) 与工程 ProjectVersion、运行日志一致。URP 17.3.0、Input System 1.20.1、Tilemap 1.0.0。
- [Colyseus 官方 Unity 指南](https://docs.colyseus.io/getting-started/unity) 给出 UPM 分支及 WebGL 消息泵注意事项。[固定提交的包清单](https://github.com/colyseus/colyseus-unity-sdk/blob/b7e379db6b57d91295047306f49c5d51fbb8a272/package.json) 标明 SDK 0.18.11、最低 Unity 2019.1。包内含 NativeWebSocket.jslib。最低版本声明不能证明特定补丁版本可用，下方列出实际构建和连接结果。
- Node 22.20.0，npm 10.9.3，TypeScript 5.9.3，@colyseus/core 0.18.30，@colyseus/ws-transport 0.18.5，测试 SDK 0.18.10。

## 结果

| 项目 | 结果和证据 |
|---|---|
| 干净安装与服务 | 通过。停止占用原生模块的进程后 npm ci --offline、npm run build 成功，独立 node dist/world.js 监听 127.0.0.1:2567。Windows 运行服务时重装依赖会遇到 EPERM，请先停服。 |
| 双 Node SDK | 通过。npm test 房间 yUL7VAaqN 验证双向移动、过期停止、非法输入和离场。 |
| Unity 编译与 Windows | 通过。Win64 日志 Build Finished, Result: Success，启动 Pixelive.exe，D3D12 和输入系统初始化，无运行异常记录。未在 Windows 原生窗口完成双人或跨端操作。 |
| Unity WebGL | 通过。WebGL 构建成功，Python HTTP 服务加载本地构建，Playwright 驱动真实 Chrome 159.0.8154.113 无头浏览器的两个独立页面。 |
| 同房与移动 | 通过。房间 yfqOZzftZ，Guest6553 按 D，Guest9349 按 W。两端最终快照均为 (2.48745, −3.48745) 和 (4.39128, 3.39128)。[第一端](evidence/first.png)和[第二端](evidence/second.png)显示同一房间与不同的跟随视角。 |
| 退出 | 通过。第二端点击 Leave 后[第一端](evidence/left.png)显示 1/2，远端角色消失。关闭第一端后服务日志人数由 1 降至 0。 |
| 遮挡 | 通过。在两次独立试跑中，从左侧出生点按 D 约 0.88 秒到立柱[前方](evidence/post.png)，再按 W 约 0.35 秒进入[后方](evidence/behind.png)，玩家被立柱遮挡。 |

## 遗留

Chrome 无头测试启用 SwiftShader 支持，控制台报告 Hidden/CoreSRP/CoreCopy 和 Hidden/Universal/HDRDebugView 无适用子着色器。截图中地面、角色、遮挡和 UI 正常。后续需用硬件加速浏览器复核，并补 Windows 与 WebGL 混合会话。未测公网、弱网、移动浏览器、生产构建和编辑器 Play 模式。

本地原始日志位于 client/Logs 的 Win64.log、WebGL.log、player.log、service.log、dual.log 和 post.log，不入库。下一阶段先复核以上兼容性，再开始圣诞小镇灰盒、出生点与权威碰撞。

---

# Phase 02 圣诞小镇本机复核记录

2026-12-28，Windows，开发分支 `dev/phase-01`，当前提交 `fe92b96`。以下仅记录本次实际执行的服务端构建、自动化测试、资产核对与 8 人持续广播基准结果；未重跑 Unity 构建或真实浏览器/原生 8 客户端实机验证。

## 1. 服务端构建与自动化测试（实测）

| 项目 | 结果与证据 |
|---|---|
| `npm.cmd run build` (`tsc`) | 通过（exit code 0）。 |
| `smoke.mjs` 单元测试 | 通过（8 人出生点、席位分配、`readySeats` 双席隔离、碰撞、走廊、地标交互、雪球动作存根）。 |
| `tick_regression.mjs` 回归 | 通过（`legacy=16.00Hz`, `deadline-15.625ms=20.00Hz`, `stall-reanchor`, `stop-cancel`, `speed+lease`）。 |
| `smoke.mjs` 8 人集成测试 | 通过（房间 `ROOhPl0WL`，`maxWorldBytes=3160`，`finalVersion=389`）。 |
| 中文昵称集成测试 | 通过（`crossSession=[圣诞小明->圣诞小明, 雪宝Player_1->雪宝Player_1, 一二三四五六七八九十甲乙丙丁->一二三四五六七八九十甲乙, <>?????->Guest-XE6-]`；全 12 字中文 8 人包长 `3402–3406 B`，距 `4096 B` 余量 `690 B`）。 |
| `bench_8p_60s.mjs`（完整 `DURATION_MS=60000`） | 通过（房间 `m1IcEPj-P`，静止 8 人 1201 帧/`19.99 Hz`/avg `50.00 ms`/p95 `62.89 ms`/max `66.37 ms`/`3123 B`；并发移动 8 人 1202 帧/`19.98 Hz`/avg `49.99 ms`/p95 `62.77 ms`/max `64.53 ms`/`3136–3169 B`；`uniqueVersions=1202`, `sharedComparisons=8414`, `mismatches=0`, `monotonicViolations=0`, `errors=0`, `disconnects=0`, `lt25=0`, `gt150=0`）。 |
| Unity Win64 构建（`6000.3.28f1`） | 通过（清理旧路径残留缓存 `Library/Bee` 后，`client/Logs/Win64-p02.log`：`Build Finished, Result: Success.`，`client/Builds/Win/Pixelive.exe` 生成于 `2026-12-28 15:31:05`）。 |
| Unity WebGL 构建（`6000.3.28f1`） | 通过（`client/Logs/WebGL-p02.log`：`Build Finished, Result: Success.`，`client/Builds/Web/index.html` 生成于 `2026-12-28 15:38:50`）。 |

## 2. 资产与 Git LFS 核对（实测）

- `client/Assets/Pixelive/Art/` 共 **58** 张 PNG（[ASSETS.md](../ASSETS.md) 登记 47 张 `pixelive_p02_runtime_47` + 11 张 `pixelive_p02_weather_lighting_v1`），全部一致。
- `client/Assets/Pixelive/Resources/Audio/` 共 **10** 个原创 WAV（`pixelive_p02_audio_v1`），全部一致。
- `client/Assets/Pixelive/Resources/Fonts/` 含 `NotoSansSC-Regular.otf` 及 `OFL.txt`（SIL OFL 1.1）。
- `git lfs ls-files` 共追踪 **69** 个对象（58 PNG + 10 WAV + 1 OTF），全部匹配。

## 3. 未测与待收口项

- **待实机演示验收**：`8` 个真实客户端（Win64 + 硬件加速浏览器 WebGL 混合）同房演示验收、音画解锁与截图证据（Issue `#3`、`#15`）。
- **待流程收口**：PR `#17`（`dev/phase-01` → `master`）代码复审（Issue `#6`、`#16`）与剩余 12 个 Issue 的核销关单。

---

# V3 裁缝铺本机收尾记录

2026-12-31，Windows，`master`。以下只记录本轮实机与构建事实。八人终验仍暂停。未推送。

## 构建

| 项目 | 结果 |
|---|---|
| Win64 `PixeliveBuild.Run` | 通过。日志 `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-win64-v3p.log` 含 `Build Finished, Result: Success.`。`Assembly-CSharp.dll` 时间 2026-12-31 16:04:26。入口 `client/Builds/Win/Pixelive.exe`。 |
| WebGL `PixeliveBuild.Run` | 通过。日志 `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-webgl-v3p.log` 含 `Build Finished, Result: Success.`。`Web.wasm` 时间 2026-12-31 16:16:09。入口为本地静态服务 `http://127.0.0.1:8080/`。 |

## 实机

| 项目 | 结果与证据 |
|---|---|
| 返回裁缝铺恢复提示 | 通过。`batch_v3_closeout_20261231_1712\07_return_toast_on.png` 出现「已恢复上次保存的造型，可随时编辑」，`08_return_toast_off.png` 提示消失。关闭时间 17:14:50.865，`SAVE_MATCH=True`。 |
| 2560×1080 超宽裁缝铺 | 通过 WebGL 视口补测。主机 1920×1080，无法做 Win64 原生超宽窗。`batch_v3_ultrawide_20261231_1719\02_webgl_2560_tailor.png`。关闭时间 17:19:56.701，`SAVE_MATCH=True`。 |
| 名牌省略 | `WebQA` / `WinQA` 显示为 `Web…` / `Win…`，与 `PixeliveNicknameLayout` 宽度估算和 UI Toolkit 省略号一致。 |

截图目录：`C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\`。
