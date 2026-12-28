# 部署规划

当前按根目录 README 在本机运行。未来 Docker Compose 默认启动单体 server，按需启用 agents 配置组，在 Runtime 上挂载 SQLite 数据卷。反向代理提供 HTTPS 与 WSS，同源托管 WebGL 并转发匹配及升级请求。密钥只注入 Runtime，禁止打入 WebGL 构建。

## 正式 / 公网 WebGL 部署前检查项

- **中文字体体积与内存评估（M2）**：当前工程内置完整版 `NotoSansSC-Regular.otf`（8,331,336 字节，约 7.95 MB，`includeFontData=true`、`Dynamic`），且 `ProjectSettings.asset` 处于开发配置（`webGLCompressionFormat: 0` 未压缩、`webGLInitialMemorySize: 32` MB）。公网或正式部署前须完成：
  1. 对 UI 文案与常用字集进行字体子集化（如 GB2312 / 通用规范汉字子集，或切换静态 SDF/位图字集），压缩首包体积与运行时字体缓存占用；
  2. 开启 WebGL 产物压缩（Brotli 或 Gzip）并在反向代理侧配置对应的 `Content-Encoding` 响应头；
  3. 结合实测首帧与动态字形图集峰值，重新评估 `webGLInitialMemorySize`（当前 32 MB）及 WASM 堆增长上限，避免低端浏览器或移动端出现初始堆抖动或 OOM。
