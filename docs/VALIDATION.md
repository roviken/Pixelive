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
