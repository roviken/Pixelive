# 架构

Unity 6.3 LTS 沿用 URP 2D、SampleScene 和正交摄像机。运行时创建 Isometric Tilemap、SpriteRenderer 与 UI Toolkit 面板。Input System 将屏幕方向映射为地面轴向，投影采用 ((x−y)/2, (x+y)/4)。相机平滑跟随，角色按最新权威位置显示，尚无插值或预测。

Node.js LTS 上的单个 TypeScript 进程使用 Colyseus 管理匹配与房间生命周期。每个房间独立持有内存映射，退出删除，空房自动销毁。服务端决定出生点、速度和边界。浏览器通过 HTTP 加载静态构建，再通过 WebSocket 连接同机服务。

后续独立 Agent Runtime 作为普通客户端接入。SQLite 只保存智能体记忆与配置，避免在房间更新循环内执行模型请求或数据库查询。Docker Compose 规划见 deploy。当前无外部数据库或微服务依赖。
