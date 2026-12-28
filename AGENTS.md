# 协作约定

从干净的 master 创建开发分支，先检查 git status，保护已有工作。保留 client 的 Unity 版本及资源 .meta 配对。禁止提交 Library、构建物、个人设置、密钥或受限素材。

变更协议时同步修改 server/world.ts、client/Assets/Pixelive/PixeliveWorld.cs、server/smoke.mjs 和 docs/NETWORK.md。使用 npm ci、npm run build、npm start 及另一终端的 npm test 验证服务。客户端改动须分别记录 Windows 和真实 WebGL 浏览器结果，区分实测、推断和未测。发布与推送需另行授权。
