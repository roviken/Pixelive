<h1 align="center">
  <img src="docs/brand/pixelive-moonlit-town.png" alt="Pixelive" width="480">
</h1>

Pixelive 是一款开源的多人像素生活游戏。你可以和朋友在圣诞树下碰面，也可以独自上线，约 AI 玩伴小雪一起散步、聊天或参加派对游戏。

[游戏玩法](#游戏玩法) · [快速开始](#快速开始) · [测试与构建](#测试与构建) · [开发文档](#开发文档) · [参与贡献](#参与贡献) · [许可证](#许可证)

项目目前处于**本地试玩阶段**，目标平台为 Windows 和 WebGL。客户端使用 Unity 和 C#，服务端基于 TypeScript 和 Colyseus。

## 游戏玩法

- 每座**圣诞小镇**最多容纳 8 名玩家。沿着石板路探索地标，在大厅聊天，或邀请同镇的朋友组队。
- 在独立试玩版中，走到**小雪**身边，点击她的名字说「陪我走走吧」，她会跟着你逛小镇。说「带我去北门」，就换她来带路。
- **雪球大战**是首个可玩的派对游戏。从北门进入雪铃竞技场，利用掩体躲避雪球，拾取护盾和弹药补给。每局支持 2–8 人，限时 90 秒，按积分排名。

<p align="center">
  <img src="docs/evidence/snowbell-playmode.png" width="640" alt="雪铃竞技场俯视图，两名玩家分处中央冰面的两侧，四周分布着掩体和补给">
  <br>
  <sub>雪铃竞技场 · Unity Play Mode 截图</sub>
</p>

### 基本操作

| 场景 | 操作 | 按键或鼠标 |
| --- | --- | --- |
| 通用 | 移动 | `WASD` 或方向键 |
| 小镇 | 自动寻路 | 单击可通行的地面 |
| 小镇 | 与地标互动或打开北门组队菜单 | 靠近后按 `E` |
| 小镇 | 在大厅发言 | 单击输入框，输入消息后按 `Enter` |
| 竞技场 | 向鼠标指向的位置投掷雪球 | 鼠标左键 |
| 竞技场 | 沿上次移动方向投掷雪球 | 空格键 |

在大厅中点击角色或昵称可以指定对话对象。**大厅消息对同镇玩家公开。**

## 快速开始

以下步骤使用 Windows PowerShell 启动本地小镇和 Unity 客户端。默认服务不包含小雪，体验她的互动功能请参阅 [AI 玩伴独立试玩指南](agents/README.md)。

### 环境要求

- Git 和 Git LFS，用于获取源码、美术和音频资源。
- Node.js 22 和 npm 10，用于构建并运行服务端。
- Unity Hub 和 Unity Editor [6000.3.28f1](client/ProjectSettings/ProjectVersion.txt)，用于运行客户端。

### 1. 获取源码

```powershell
git lfs install
git clone https://github.com/roviken/Pixelive.git
cd Pixelive
git lfs pull
```

### 2. 启动服务端

```powershell
cd server
npm.cmd ci
npm.cmd run build
npm.cmd start
```

看到 `Pixelive listening 127.0.0.1:2567` 后，保持此终端运行。默认服务只接受本机连接。

### 3. 进入小镇

1. 在 Unity Hub 中添加并打开仓库下的 `client` 目录，等待资源导入完成。
2. 打开 `Assets/Scenes/SampleScene.unity`，点击 **Play**。也可以直接运行已构建的 Windows 或 WebGL 客户端，见下方构建说明。
3. 点击 **开始游戏**，在裁缝铺选择冬野或小莓并调整搭配，输入昵称后确认造型，再保存并进入小镇。

进入后，左上角会显示房间编号和人数。点击 **返回选角** 会回到裁缝铺。要验证多人同步，可在同一台电脑上再启动一个客户端，确认两个角色在同一房间内能看到彼此移动。

## 测试与构建

<details>
<summary>运行服务端测试</summary>

保持服务端运行，确认测试房间空闲。在仓库根目录另开一个 PowerShell 终端，依次运行以下命令。显式指定端口可以让所有脚本连接同一个服务。

```powershell
cd server
$env:PORT = "2567"
npm.cmd test
npm.cmd run test:battle
node chat_smoke.mjs
```

这些测试覆盖小镇联机、广播频率、中文昵称、雪球战斗和聊天。运行 `node bench_8p_60s.mjs` 可另做 60 秒的 8 人广播基准测试。

服务端测试使用 Node.js 客户端。Windows 和真实浏览器中的渲染与操作需要单独验证。

</details>

<details>
<summary>构建 Windows 和 WebGL 开发版</summary>

在 Unity Hub 中安装对应平台的构建模块，关闭占用该项目的 Unity 编辑器。在仓库根目录运行以下命令。如果 Unity 安装在其他位置，请先调整 `$unity`。

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
$project = (Resolve-Path .\client).Path
New-Item -ItemType Directory -Force -Path "$project\Logs" | Out-Null

foreach ($target in 'Win64', 'WebGL') {
    $log = "$project\Logs\$target.log"
    $arguments = "-batchmode -quit -projectPath `"$project`" -buildTarget $target -executeMethod PixeliveBuild.Run -logFile `"$log`""
    $build = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
    if ($build.ExitCode -ne 0) { throw "构建失败，请查看 $log" }
}
```

保持游戏服务运行。Windows 版直接运行 `client/Builds/Win/Pixelive.exe`。WebGL 版可用 Python 3 从仓库根目录启动静态文件服务。

```powershell
python -m http.server 8080 --bind 127.0.0.1 --directory client/Builds/Web
```

在桌面浏览器打开 [本地 WebGL 客户端](http://127.0.0.1:8080/)。两端加入同一房间后，检查移动同步、相机跟随、场景遮挡和离场清理。开发构建会记录位置快照，仅供本地测试。

</details>

Windows 和 WebGL 已分别完成部分试玩验证，完整的跨端对局仍待验收。详见[小镇验证记录](docs/VALIDATION.md)和[竞技场测试报告](docs/SNOWBELL_ARENA.md)。

## 开发文档

| 目录 | 内容 | 相关文档 |
| --- | --- | --- |
| [client/](client/) | Unity 客户端、场景与交互 | [项目架构](docs/ARCHITECTURE.md) · [构建脚本](client/Assets/Pixelive/Editor/PixeliveBuild.cs) |
| [server/](server/) | 房间管理、状态同步与战斗判定 | [联机协议](docs/NETWORK.md) · [战斗规则](docs/BATTLE.md) |
| [agents/](agents/) | AI 玩伴、对话与本地试玩 | [智能体设计](docs/AGENT_DESIGN.md) · [试玩与测试](agents/README.md) |

更多派对游戏、家园玩法和 AI 长期记忆仍是未来设想。开发历程见[早期玩法设计](docs/GAME_DESIGN.md)和[阶段路线图](docs/ROADMAP.md)。

## 参与贡献

欢迎通过 [GitHub Issues](https://github.com/roviken/Pixelive/issues) 报告问题或讨论玩法。报告问题时，请附上运行平台、复现步骤、预期结果和实际表现。

提交 Pull Request 前，请阅读[协作约定](AGENTS.md)，说明改动范围和测试结果。修改 Unity 资源时请保留对应的 `.meta` 文件。

## 许可证

项目代码采用 [MIT 许可证](LICENSE)。美术、音频和第三方资源的来源、许可及署名要求见[素材清单](ASSETS.md)。
