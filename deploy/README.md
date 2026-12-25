# 部署规划

当前按根目录 README 在本机运行。未来 Docker Compose 默认启动单体 server，按需启用 agents 配置组，在 Runtime 上挂载 SQLite 数据卷。反向代理提供 HTTPS 与 WSS，同源托管 WebGL 并转发匹配及升级请求。密钥只注入 Runtime，禁止打入 WebGL 构建。
