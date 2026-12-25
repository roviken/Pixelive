# Pixelive

开源 AI 原生多人像素世界。第一阶段只开放双人同图自由移动，真人与自主智能体共处是后续目标。

## 本地启动

从仓库根目录运行，使用 Node.js 22 LTS（本次为 22.20.0）、npm 10、Git、Unity 6000.3.28f1 和 Windows、WebGL 构建模块。首次安装需访问 npm 和 GitHub 公共依赖。

```powershell
cd server
npm.cmd ci
npm.cmd run build
npm.cmd start
```

服务默认只监听 127.0.0.1:2567。另开终端在 server 执行 npm.cmd test，需空房。测试通过真实 WebSocket 使用两个 Node SDK 客户端，不覆盖 Unity 渲染或浏览器。

用 Unity 打开 client，进入 Assets/Scenes/SampleScene.unity，点击 Play。使用默认随机昵称或输入 1 至 12 位英文、数字、下划线或连字符，点击 Join world。黄色为自己，珊瑚色为对方，WASD 或方向键移动。点击 Leave 退出。房间满员时新连接进入其他房间。

## 构建与验收

关闭占用本工程的编辑器。在仓库根目录执行以下 PowerShell 命令，按实际安装位置调整路径。

```powershell
$unity = 'D:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$p = (Resolve-Path client).Path
foreach ($target in 'Win64','WebGL') {
  $job = Start-Process $unity -Wait -PassThru -ArgumentList "-batchmode -quit -projectPath `"$p`" -buildTarget $target -executeMethod PixeliveBuild.Run -logFile `"$p/Logs/$target.log`""
  if ($job.ExitCode) { throw "请查看 $target.log" }
}
python -m http.server 8080 --bind 127.0.0.1 --directory client/Builds/Web
```

运行 client/Builds/Win/Pixelive.exe 或在桌面浏览器打开 http://127.0.0.1:8080/ 。两端分别加入，核对房间 ID 相同、均显示 2/2。依次移动两端角色，检查对方同步、摄像机跟随、立柱前后遮挡。任一端离开后另一端应显示 1/2 且移除角色。开发构建会记录位置快照，仅适合本机测试。

## 设计与维护

- [玩法](docs/GAME_DESIGN.md) · [架构](docs/ARCHITECTURE.md) · [联机协议](docs/NETWORK.md)
- [智能体设计](docs/AGENT_DESIGN.md) · [路线图](docs/ROADMAP.md) · [验证记录](docs/VALIDATION.md)
- [贡献约定](AGENTS.md) · [素材来源](ASSETS.md) · [MIT 许可](LICENSE)
