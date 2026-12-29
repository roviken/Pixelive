# 小雪 · 本地 Agent 试玩

先在 server 目录运行 npm ci 和 npm run build。使用 Node.js 22，启动脚本默认连接本机 2628 端口，Play-Typing.cmd 使用 2738。

已有 Windows TypingPreview 时，双击 Play-Xiaoxue.cmd，在控制台隐藏输入 Gemini 密钥。进入小镇北门，创建队伍，选择「邀请 [AI] 小雪」，等待她接受后开始匹配。退出游戏时启动器关闭本次服务器和 Agent。无需修改 Unity 工程。

从项目根目录运行以下命令可单独测试。

- node agents/preview.mjs --headless --rules  启动独立本地服务和规则模式，无需密钥。
- node agents/team-smoke.mjs  在另一个终端模拟玩家从出生点前往北门，邀请小雪，检查同队和实际投掷。请使用空闲的测试小镇。
- node agents/preview.mjs --headless --once  最多请求一次 Gemini。控制台输出 Gemini decision 表示有效决策。
- node agents/preview.mjs --ffa  小雪到达北门后主动报名一次混战。
- node agents/gemini-smoke.mjs  独立检查 Gemini 连接。

默认模型 gemini-4-hydrogen，可用 GEMINI_MODEL 修改。默认每次运行最多 4 次模型请求，含失败尝试。可在环境变量 GEMINI_API_KEY 中提供密钥，请勿写入仓库。模型只接收人数、距离、生命值等摘要。只接受预定义目标，过期结果丢弃。模型不可用或预算耗尽时继续本地行动。邀请由本地规则自动接受。

仅在 HOST=127.0.0.1 且 PIXELIVE_LOCAL_AGENT=1 的试玩服务中允许 agent 进入匹配。身份由本地客户端声明，未接入生产认证。附近聊天用本地规则和当前玩家的上一轮问答处理简单追问，默认不向 Gemini 传输消息，无长期记忆。测试使用独立房间，不连接已有的 2616 试玩服务。

## 附近对话

双击 Play-Typing.cmd 启动免密钥版，小雪会在出生点等待第一位玩家。靠近 5 格内，在左下角的大厅输入「你好」「跟我走」「去北门」「停一下」「组队」等。跟随最长 45 秒，带路最长 25 秒。组队后优先进入比赛。离开范围仍可查看近期消息。大厅里可说「小雪，在干嘛？」让附近的小雪回应。大厅消息对同镇玩家可见。记录保留最近 200 条，离开小镇清空。向上滚动阅读时不会跳回底部。

在全新 --headless --rules 实例上执行 node agents/team-smoke.mjs --social，验证问候、跟随、停止、超距过滤及组队战斗。Windows TypingPreview 已验证发送和回复，未测试 WebGL。

## 性格与交谈

修改 xiaoxue.json 后重新启动 Agent。temperament 描述模型决策偏好，interests、greetings、listening 和 returnGreeting 用于本地对话。favoritePlaces 让 tree、post、gate 在闲逛时有更高概率被选中。responseMs、restMs 是随机范围，距离以格为单位。记忆只在当前连接中保留，按玩家会话区分。

初次问候等 30 秒。收到普通对话后暂停闲逛，保持到对方告别、断线、离开 5 格超过 4 秒或切换到组队等状态。明确的跟随和带路指令会触发移动，其他对话恢复停留。没有输入框焦点上报，首次打字超过 30 秒尚未发出时可能错过问候。测试命令为 node --test agents/conversation.test.mjs。

## 小镇点击与说话

点击其他玩家或小雪的角色、昵称只选择说话对象。点击输入框后才能打字，回车或数字键盘回车发送、清空文字并保留输入焦点，可连续聊天。点击框外保留草稿并恢复方向键和 WASD 移动。选中对象保持到取消、Esc 或对方离开。消息对同镇玩家公开。点击可行走地面规划路线，WASD 接管移动。竞技场左键仍用于投掷。

Windows 试玩版使用模拟指针和回车事件验证。WebGL、实体键盘中文候选上屏未测。

## 小雪的聊天风格

Play-Typing.cmd 使用本地规则，双击即可试玩。语气和场景例句在 xiaoxue.json。普通 Gemini 启动仍只使用行动决策摘要。仅在所有参与者同意将聊天发给 Google 的本地测试中，才可在根目录执行 node agents/preview.mjs --model-chat。开启后会把玩家点选小雪后发送的大厅发言和同一玩家最多三轮近期对话发送给 Gemini，不附加昵称或会话 ID。请勿输入敏感内容。输出只用于说话。动作指令在本地处理，超时 4.5 秒、预算耗尽或输出不合规时使用本地回复。聊天和战术共享每次启动最多 4 次请求的测试预算。

Windows 已模拟长按 W/S 验证滚动条保持不动，并验证昵称移出画面隐藏、返回恢复。WebGL 未测。
