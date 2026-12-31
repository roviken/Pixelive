# Pixelive 项目交接状态

本文件记录可恢复的实际进度。阶段完成时在文末追加新记录，不改写既有段落。网页原型与 Unity 客户端分开写；已验证与待验分开写。远端 GitHub 未能核实时标为未知。

---

## 2026-12-31 14:15 首次记录

记录人：LAB-游戏开发。工作区 `D:\workSpaces\DEVLAB\Pixelive`。本次只新增本文件，未改创角代码与未提交资源，未提交，未推送。

### 当前结论

- Phase 01 本机双人联机已有历史验收记录，见 [VALIDATION.md](VALIDATION.md)。
- Phase 02 八人小镇核心开发已有本机服务端与构建记录；**八人终验仍暂停**，未放行。
- 网页裁缝铺 V3（`Tailor46V3.html`）已作为对照基准；Unity 原生创角仍在收尾，尚未交付最终试玩版。
- 北门人数文案修复按业主要求暂停。
- GitHub CLI 当前未登录（`gh auth login`），Issue / PR 远端状态未知。

### 仓库与版本

| 项 | 实测 |
|---|---|
| 分支 | `master`，跟踪 `origin/master`，本地领先 1 个提交 |
| HEAD | `880f82e` `docs(design): archive character selection v1 concept images and spec` |
| `origin/master` | `eaf4fdd`（本机 remote-tracking，未向远端 fetch 复核） |
| 工作区 | 不干净。创角改动未提交，含已修改客户端/服务端文件与未跟踪 `Resources/Tailor/` |
| Unity | `6000.3.28f1` |
| 推送 | 未推送。业主要求不擅自推送，不改写既有 SHA |

未提交改动（只读 `git status`，14:08）：`ASSETS.md`、`PixeliveBuild.cs`、`PixeliveEntryStateMachine.cs`、`PixeliveProtocol.cs`、`PixeliveUiController.cs`、`PixeliveWorld.cs`、`UnityConnectSettings.asset`、`docs/NETWORK.md`、`server/plaza.ts`、`server/smoke.mjs`、`server/world.ts`，以及未跟踪的裁缝铺脚本与 `client/Assets/Pixelive/Resources/Tailor/`。恢复时先保护这些改动，不要回退。

### 架构决策及原因

沿用现有架构，不另起炉灶。原因是业主要求不擅自改整体技术架构，且当前工作区已有未提交创角实现。

- 客户端：Unity 6.3 LTS、URP 2D、UI Toolkit。创角做成原生全屏界面，对照网页 V3，不把网页嵌进 Unity。
- 服务端：Node.js + Colyseus，单房小镇 8 人。入口准备以服务端快照为准：进区只提示，主动 `setReady` 才计数；`readyCount==2` 且 `phase=ready_complete` 时只显示已到齐，不倒计时、不传送、不战斗。
- 外观：男女分款（发型、帽子、发饰、服装、鞋）与通用槽（发色、眼镜、围巾、背饰）分开；切换角色保留各自搭配，不适配则回落默认款。协议见工作区未提交的 [NETWORK.md](NETWORK.md)。
- 素材：先导入 Tailor46V2 分层，再按业主 V3 任务接入 `Tailor46V3UnityPack` 四向与戴帽压发。客户端继续用占位/阶段素材推进，正式美术方案确认后再作为最终导入依据。
- 构建：同一源码分别出 Win64 与 WebGL。提交说明用英文；群内沟通用中文。

### 网页与 Unity 进度

#### 网页

| 项 | 状态 |
|---|---|
| 对照页 | `C:\Users\xudan\AppData\Roaming\orca\chat-scratch\82a9b85bdd5b3a4aa07fa329848b9707\TailorV3\Tailor46V3.html` |
| 对照截图 | `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\web_1440.png`、`web_1280.png`、`web_ultrawide.png`、`web_narrow.png`（2026-12-31 13:33–13:34） |
| 已看到的网页基准 | 1440 全屏创角；昵称占位为空（`0/12`）；男款默认发型页；无 Unity Development Build 水印 |
| 待验 | 本轮未重新打开网页做交互验收；网页本身不是 Unity 交付物 |

#### Unity 客户端

工程内 Tailor PNG 实测（14:09）：`Layers=448`，`HairHatFitted=288`，`HatMasks=48`，`Ui=5`，合计 **789**。与 worker 14:02 进度一致。V3 包已进入工程。

| 项 | 已验证 | 待验 |
|---|---|---|
| 全屏创角 | 1440 / 1280 可进裁缝铺，见 `v3h_1440_tailor.png`、`v3h_1280_tailor.png` | 与网页同状态、同尺寸的最终对照尚未作为收尾交付 |
| 超宽 | `v3h_ultrawide_tailor.png` 画面铺满，未见上下黑边 | 最终同版 WebGL 超宽未复测 |
| 窄屏 | `v3h_narrow_tailor.png` 服装名「紫夜牛角大衣」单行；`v3i_narrow_female_hair.png` 仍是窄屏穿搭页 | 窄屏发型名最终复测仍待 worker 收尾确认 |
| 男女切换 / 试穿 | 阶段图可见女角试穿与分层，如 `milestone_tryon.png`、`v3h_1440_tailor.png` | 男女独立搭配保存、入镇后互见尚未用本轮同版双端复测 |
| 四向帽子压发 | 资源已在工程内；`v3i_1440_male_hat_front/right/back.png` 已拍 | 这三张画面几乎相同，角色仍朝右侧，**四向旋转未验证通过**。worker 正在重拍 |
| 昵称存档 | 现有存档昵称「冬野」仍能显示，未删除 | 隔离空白存档默认空昵称尚无本轮截图 |
| 入镇 / 重连 / 跨端 | 更早阶段有 `v3d_1440_reconnect.png` 等 | 本轮同版 Win64/WebGL 入镇重连与跨端同步未完成 |
| 英文提交 | 无本轮创角提交 | 收尾验证通过后才提交，不推送 |

截图目录：`C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\`。

### 构建与验证证据

| 端 | 日志 | 结果 | 产物时间 | 说明 |
|---|---|---|---|---|
| Win64 | `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-win64-v3h.log` | `Build Finished, Result: Success.` | 日志与 `Pixelive.provenance.json` 为 13:52；`Assembly-CSharp.dll` 13:52:03 | provenance：`revision=880f82e`，`dirty=true`，目标 `Builds/Win/Pixelive.exe`。`Pixelive.exe` 文件时间仍显示 2026-12-28 15:31:05，不能单凭 exe 时间判断新旧 |
| WebGL | `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-webgl.log` | `Build Finished, Result: Success.` | `Web.data` 12:52，`Web.wasm` 12:53 | **早于 13:52 Win64**，不是同版。`index.html` 时间仍为 2026-12-28 15:38:50 |
| 旧包 | `client/Builds/Win/Pixelive.exe`、`client/Builds/Web/index.html` | 12-28 八人阶段产物时间戳仍在 | 2026-12-28 | 不能当作本轮创角新包的唯一依据 |

Phase 02 服务端自动化与 12-28 双端构建见 [VALIDATION.md](VALIDATION.md)。那些记录早于本轮创角，不能代替当前 Unity 创角验收。

### 未完成任务

1. Unity 创角 V3 收尾（进行中）：四向帽子实机旋转与压发、隔离空存档空昵称、同版 WebGL 重建、搭配保存、入镇重连、跨端互见、与网页对照、剩余差异说明、英文提交。执行者保持为现有 Unity worker，不另开第二人。
2. 北门人数状态文案与生僻字提示：暂停。停点 `fix/p02-8p-hud-copy` @ `9919efb`，工作区当时干净，未推送。待业主明确恢复。
3. 八人同镇跨端终验：暂停，未放行。
4. 本交接文档：阶段完成后再追加更新。

### GitHub Issue 与 PR

本机 `gh` 未登录，**远端 Issue / PR 当前状态未知**，未核销、未评论、未合并。

仅能引用仓库内 2026-12-28 的本地记录，不能当作今日远端事实：

- [VALIDATION.md](VALIDATION.md) 写过待实机验收 Issue `#3`、`#15`，待复审 PR `#17`（`dev/phase-01` → `master`）及 Issue `#6`、`#16`，以及其余 Issue 关单。
- README 指向 `https://github.com/roviken/Pixelive`。
- 本地英文 PR 候选分支记录停在 `pr/p02-8p-town` 同步至 `f1a7d46`（2026-12-28）。该分支今日是否仍指向同一提交，未再打开该分支核对。

登录 GitHub 后应重新列出 open Issue 与 PR，再更新本节。

### 阻塞

- 创角最终交付被未完成的四向实拍、空昵称、同版 WebGL 和跨端复测挡住；当前无执行停滞，Unity worker 仍在跑。
- GitHub 远端未知：`gh` 需要 `gh auth login`。
- 八人终验与北门文案被业主要求暂停，不是技术失败。
- 工作区有大量未提交创角改动；任何恢复操作都不得覆盖或丢弃它们。

### 恢复步骤

1. 打开 `D:\workSpaces\DEVLAB\Pixelive`，确认仍在 `master` @ `880f82e`，先看 `git status`，保护未提交改动。不要 `reset`、不要切走工作区、不要推送。
2. 若 Unity 创角仍在进行：只接续原 worker，不另开第二名 Unity worker，不打断正在跑的构建或实拍。
3. 创角收尾顺序：确认四向帽子实机旋转与压发 → 隔离空白存档空昵称且保留「冬野」存档 → 同一源码重建 WebGL → 保存 / 入镇 / 重连 / 跨端 → 与网页同尺寸对照 → 英文提交，不推送。
4. 北门文案：等业主明确恢复后，再核对 `fix/p02-8p-hud-copy` @ `9919efb`，然后双端构建与交付。
5. 八人终验：等业主明确恢复后再做 Win64 + WebGL 跨端演示，不提前放行。
6. 需要 GitHub 事实时先 `gh auth login`，再核对 Issue / PR；在此之前保持「未知」。
7. 本文件在下一阶段完成时追加新日期段落，保留本节。

### 本轮未做

- 未中断、未重派 Unity 创角 worker。
- 未改创角代码、场景或 Tailor 资源。
- 未删除存档。
- 未提交、未推送。
- 未恢复北门文案或八人终验。

---

## 2026-12-31 14:30 超宽验收更正与标注修复排队

本节追加，不改写 14:15 首次记录。协调侧只更正文档，未改创角代码。

### 超宽更正

此前把约 16:9 的宽屏截图写成超宽验收，该结论作废。14:30 实测像素尺寸：

| 文件 | 实测尺寸 | 说明 |
|---|---|---|
| `web_ultrawide.png` | 1920×1080 | 16:9，不是 21:9 |
| `v3g_ultrawide_tailor.png` | 1904×1041 | 窗口化约 16:9 |
| `v3h_ultrawide_tailor.png` | 1904×1041 | 窗口化约 16:9 |
| `v3k_ultrawide_tailor.png` | 1920×800 | 更宽但不是 2560×1080 |

真实超宽待补测 **2560×1080**。在该尺寸实拍出来之前，不得把上述文件当作超宽通过证据。

### 标注差异

UI 对照给出 5 张标注图，路径见 Item 50。优先待修：390×844 底栏裁切与对比顶栏叠字、1440 切人/试穿舞台偏移与箭头遮挡、恢复提示常驻。已排队给原 Unity worker，未另派工、未打断当前四向重拍。

### 昵称规则更正

- 新档昵称默认空。
- 旧档仅在能明确识别为系统预填时才去掉。
- 不能只因昵称等于「冬野」就清除玩家自填昵称。
- 已有存档不删除。

---

## 2026-12-31 17:20 V3 裁缝铺收尾

本节追加，不改写上文。未推送。八人终验与北门文案仍暂停。

### 仓库

| 项 | 实测 |
|---|---|
| 分支 | `master`，本地领先 `origin/master` |
| 上一提交 | `f3fed60` `feat(client): ship V3 tailor shop with independent outfits and town appearance sync` |
| 工作区 | 收尾前干净；本节与 README / VALIDATION 为本次文档更新 |
| 推送 | 未推送 |

### 构建来源

| 端 | 日志 | 结果 | 可玩入口 | 时间 |
|---|---|---|---|---|
| Win64 | `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-win64-v3p.log` | `Build Finished, Result: Success.` | `client/Builds/Win/Pixelive.exe` | `Assembly-CSharp.dll` 2026-12-31 16:04:26；`Pixelive.exe` 仍显示 2026-12-28 15:31:05，不能单凭 exe 时间判断 |
| WebGL | `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\unity-webgl-v3p.log` | `Build Finished, Result: Success.` | `python -m http.server 8080 --directory client/Builds/Web`，打开 `http://127.0.0.1:8080/` | `Web.data` 16:13:58，`Web.wasm` 16:16:09；`index.html` 仍为 2026-12-28 15:38:50，桌面画布默认 960×600 |

`client/Builds/Win/Pixelive.provenance.json` 仍是 13:52 旧记录，`revision=880f82e`，不能代表 16:04 / 16:16 这版产物。

### 本轮证据

- 返回裁缝铺恢复提示：`C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\batch_v3_closeout_20261231_1712\`。`07_return_toast_on.png` 显示「已恢复上次保存的造型，可随时编辑」，`08_return_toast_off.png` 提示消失。Win64 PID 23944，关闭时间 2026-12-31 17:14:50.865，`SAVE_MATCH=True`，昵称仍为「冬野」。
- 2560×1080 超宽：主机屏幕 1920×1080，Win64 无法拉到该尺寸。改用 WebGL 视口，并把默认 960×600 画布调到 2560×1080。有效截图在 `C:\Users\xudan\AppData\Local\Temp\pixelive-tailor-v1\batch_v3_ultrawide_20261231_1719\02_webgl_2560_tailor.png`，关闭时间 2026-12-31 17:19:56.701，`SAVE_MATCH=True`。
- 小镇名牌把 `WebQA` / `WinQA` 显示成 `Web…` / `Win…`：代码里标签宽度按 ASCII 12.5px 估算，同时开启 `textOverflow: Ellipsis`。5 个拉丁字母在 19px 粗体下会被裁成省略号，悬停可看全名。这是当前名牌布局的预期表现。

### 仍保留的差异

- Win64 原生 2560×1080 窗口未在本机实拍。
- WebGL 默认画布仍是 960×600，超宽验收依赖临时放大画布。
- 八人终验、北门文案继续暂停。
