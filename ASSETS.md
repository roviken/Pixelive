# 素材清单

## 项目标识

[Pixelive 月光小镇 Logo](docs/brand/pixelive-moonlit-town.png) 由 Pixelive 项目使用 ImageGen 生成。基于项目自制的月光小镇方案，在字母 P 上加入两位并肩赏月的像素角色。未引用外部素材，未单独指定许可或署名要求。透明 PNG 仅用于 README，作为普通 Git 文件保存。

## Phase 01 基础资源与依赖

场景沿用既有 Unity 模板和 URP 2D 设置，主题来自 Unity 内置资源，遵循 Unity 对应许可。Colyseus Unity SDK 通过 UPM 引用，遵循其 MIT 许可。占位三角标记与缺省回退图形由 `PixeliveWorld` 运行时按像素生成，随本仓库 MIT 许可提供。

后续素材需记录作者、原链接、许可版本、署名要求和修改范围。禁止将未取得分发权的资源放入版本库。

## 第二阶段（P02）唯一运行时正式像素美术与来源登记

以下原创像素美术已完成来源与授权审核，**已随 `5b4cfdb` 导入 `client/Assets/Pixelive/Art/`**（全部 47 张 PNG 经 Git LFS 追踪并保留配对 `.meta`；`docs/evidence/*.png` 按根目录 `.gitattributes` 豁免为常规 Git 对象）。

### 1. 已入库运行时整合包：`pixelive_p02_runtime_47`

| 字段 | 记录 |
|---|---|
| 整合包 | `pixelive_p02_runtime_47.zip`（66,094 字节，SHA-256：`de1306f7c2efbbf5a216de75b866774194d21e92e2a019a0b03b7650832e3f11`） |
| 落位路径与状态 | 已随 `5b4cfdb` 导入 `client/Assets/Pixelive/Art/`（Git LFS，47/47 指针已核验；`PixeliveArtCatalog.asset` 引用全部资产） |
| 构成 | **47 张唯一运行时 PNG**（`v1.1` 非角色 45 张 + `v3` 角色图集 2 张）：`Tiles` 12、`Buildings` 5、`Props` 15、`VFX` 13、`Characters` 2；未导入 `Previews/` 或任何历史单帧备份 |
| 作者 / 来源 | Pixelive 项目组原创程序化生成（`Python 3.13 + Pillow 11.1.0`；无外部素材输入、无 AI 图像模型参与） |
| 许可版本 | `MIT (project-original)`，随仓库根目录 `LICENSE`（MIT）提供 |
| 署名要求 | 随仓库 `LICENSE` 保留版权与许可声明，无额外第三方署名义务 |
| 质量与导入规格 | 全部 8-bit RGBA、纯二值透明（`BAD_ALPHA=0`）、无重复 SHA-256；Unity 统一 `Sprite (2D and UI)`、`PPU=64`、`Filter Mode=Point`、`Compression=None`、`Mip Maps=Off` |
| 图集切片 | `char_boy_sheet_640x256.png` 与 `char_girl_sheet_640x256.png`：`10×4`（`64×64`）、Pivot `(0.5, 0.125)`；`vfx_snow_hit_sheet_256x64.png`：`4×1`（`64×64`）、Pivot `(0.5, 0.5)` |

### 2. 原始源包：`pixelive_art_bundle_v1.1` 非角色素材（不含 v1.1 角色图集）

| 字段 | 记录 |
|---|---|
| 压缩包 | `pixelive_art_bundle_v1.zip`（355,425 字节，SHA-256：`2e2fe0fa204bc79d511c9f5448d17df8e021109cdcf162ed3cacc631c99830bb`） |
| 数量与分类 | 51 张非角色 PNG（`Tiles` 12、`Buildings` 7、`Props` 15、`VFX` 17），含 45 张运行时（44 `runtime` + 1 `runtime_sheet`：`VFX/vfx_snow_hit_sheet_256x64.png`）与 6 张备份（4 `source_frame_backup` + 2 `single_layer_backup`） |
| 作者 / 来源 | Pixelive 项目组原创程序化生成（`Python 3.13 + Pillow 11.1.0`；无外部素材输入、无 AI 图像模型参与） |
| 许可版本 | `MIT (project-original)`，随仓库根目录 `LICENSE`（MIT）提供 |
| 署名要求 | 随仓库 `LICENSE` 保留版权与许可声明，无额外第三方署名义务 |
| 修改范围 | 未修改像素；仅提取 45 张运行时 PNG 随 `5b4cfdb` 导入并按清单配置 Pivot 与导入参数，6 张备份保留在工程外归档目录未入库 |
| 入库策略 | 运行时子集已随 `5b4cfdb` 导入 `client/Assets/Pixelive/Art/`（Git LFS + 配对 `.meta`）；原压缩包保留于工程外归档目录未覆盖 |

### 3. 原始源包：`pixelive_chars_anim_v3` 角色动画图集（替代 v1.1 角色 320×256 与 v2 动画）

| 字段 | 记录 |
|---|---|
| 压缩包 | `pixelive_chars_anim_v3.zip`（167,959 字节，SHA-256：`85bd320dea3a6571576407ec02951d41a7bb3962525b4b43e6e678c694598b5b`） |
| `Boy/char_boy_sheet_640x256.png` | 640×256，10 列×4 行，单格 64×64，21 色，二值透明 `[0,255]`，Pivot `(0.5, 0.125)`，SHA-256：`aff7e67245e61c2dd8ef7cd4b8b3cd9365ef8b7f193b7a932580a9a892312f23` |
| `Girl/char_girl_sheet_640x256.png` | 640×256，10 列×4 行，单格 64×64，18 色，二值透明 `[0,255]`，Pivot `(0.5, 0.125)`，SHA-256：`80544ad19a866e161fe5ee5e4a98ccfdc87f8005f550a81593467d6a43bd3790` |
| 布局约定 | 行：`SE` / `SW` / `NE` / `NW`；列：`idle` / `walk_a` / `walk_pass_a` / `walk_b` / `walk_pass_b` / `throw_windup` / `throw_release` / `throw_recover` / `hit_recoil` / `hit_recover` |
| 作者 / 来源 | Pixelive 项目组原创程序化生成（`Python 3.13 + Pillow 11.1.0`；无外部素材输入、无 AI 图像模型参与） |
| 许可版本 | `MIT (project-original)`，随仓库根目录 `LICENSE`（MIT）提供 |
| 署名要求 | 随仓库 `LICENSE` 保留版权与许可声明，无额外第三方署名义务 |
| 修改范围 | 未修改像素；已随 `5b4cfdb` 导入并通过 Unity `ISpriteEditorDataProvider` 切出各 40 帧（`PPU=64 / Point / Uncompressed / MipMaps=Off`） |
| 入库策略 | 已随 `5b4cfdb` 导入 `client/Assets/Pixelive/Art/Characters/`（Git LFS + 配对 `.meta`）；`v1.1` 角色图集与 `v2` 动画已被替代，不再入库；原压缩包保留于工程外归档目录未覆盖 |

### 4. 已入库开源中文字体：`Noto Sans SC Regular`（WebGL / Win64 UI 与 WorldUI 昵称）

| 字段 | 记录 |
|---|---|
| 字体文件 | `NotoSansSC-Regular.otf`（Version 2.004，8,331,336 字节，SHA-256：`faa6c9df652116dde789d351359f3d7e5d2285a2b2a1f04a2d7244df706d5ea9`） |
| 作者 / 来源 | Adobe & Google Noto Fonts（© 2014-2021 Adobe；设计者 Ryoko NISHIZUKA、Paul D. Hunt 等），源自 `https://github.com/notofonts/noto-cjk`（本地复核自工程外开源副本） |
| 许可版本 | **SIL Open Font License 1.1**（`http://scripts.sil.org/OFL`），完整许可全文及首行 `Copyright 2014-2021 Adobe` 版权头随附于同目录 `OFL.txt`（4,387 字节 LF / Windows CRLF 检出 4,481 字节） |
| 署名要求 | 随分发包保留 `© 2014-2021 Adobe` 版权声明及 `OFL.txt` 全文，无单独销售字体软件限制 |
| 修改范围 | 未修改（原始 OTF，Unity 导入设置 `includeFontData=true`、`Dynamic`）；同目录 `OFL.txt` 首行已补齐 Adobe 2014-2021 版权声明头 |
| 本地路径与分发策略 | `client/Assets/Pixelive/Resources/Fonts/NotoSansSC-Regular.otf`（`.gitattributes` `*.otf` 已走 Git LFS，保留配对 `.meta`）与 `OFL.txt`（常规文本） |
| 覆盖验证 | cmap format 12 实测覆盖全部 374 项去重 UI/运行时文案字符（含 `—`、`…`、`✓`、`←`、`·`、全角标点、中文及 ASCII），0 缺字 |
| WebGL 体积与内存评估（M2） | 当前 P02 内网开发包保留完整 7.95 MB（8,331,336 B）字库以确保任意中文昵称与长文案零缺字；公网/正式部署前应结合常用字子集化（如 GB2312/通用规范汉字子集）、WebGL Brotli 压缩及 `PlayerSettings.WebGL.initialMemorySize` 实测调优首屏加载与 WASM 堆占用 |

### 5. 已入库原创音频资产：`pixelive_p02_audio_v1`（#14）

| 字段 | 记录 |
|---|---|
| 整合包 | `pixelive_p02_audio_v1.zip`（11,376,301 字节，SHA-256：`89601476ea92f1a7f84747aea0049b849969f48291a8354bd67ac6021e576eda`） |
| 落位路径与状态 | 已导入 `client/Assets/Pixelive/Resources/Audio/`（10 条 WAV，全部经根 `.gitattributes` `*.wav lfs` 纳入 Git LFS 并保留配对 `.meta`，含 Standalone 与 WebGL 平台覆盖设置） |
| 作者 / 来源 | Pixelive 平台工程原创程序化合成（`generate_pixelive_audio.py`，Python `numpy`/`scipy`/`wave` 固定种子；无第三方采样、无免版税素材库片段、无 AI 音频生成模型参与） |
| 许可版本 | `MIT (project-original)`，随仓库根目录 `LICENSE`（MIT）提供 |
| 署名要求 | 随仓库 `LICENSE` 保留版权与许可声明，无额外第三方署名义务 |
| 修改范围 | 未修改音频波形；按 `README_AUDIO_INTEGRATION.md` 与 Unity 6 WebGL Audio 兼容性（WebGL 覆盖使用 `DecompressOnLoad` + `AAC`/`PCM` 避免 FMOD FSB 报错）配置导入参数，并通过 `PixeliveAudioManager` 接入多通道播放与 WebGL 首次手势解锁 |

| 文件 | 用途 | 时长 | 循环 | SHA-256（前缀） | 许可 |
|---|---|---:|---|---|---|
| `bgm_christmas_town_loop.wav` | 圣诞小镇主场景背景音乐（90 BPM，F 大调八音盒/钢片琴/弦乐垫） | 32.0s | 是 | `669620a8` | MIT (project-original) |
| `amb_winter_wind_loop.wav` | 冬日微风环境音 | 20.0s | 是 | `2cfb5a5c` | MIT (project-original) |
| `amb_sleigh_bells_soft.wav` | 远处轻柔雪橇铃环境点缀 | 16.0s | 是 | `4d7b4604` | MIT (project-original) |
| `sfx_bell_chime.wav` | 铃声提示（祝福/地标查看） | 1.8s | 否 | `bf465398` | MIT (project-original) |
| `sfx_ready_complete.wav` | 北门 2/2 双方准备完成和弦提示 | 2.4s | 否 | `b2e25395` | MIT (project-original) |
| `sfx_ready_cancel.wav` | 取消准备 / 离开准备区提示 | 0.72s | 否 | `f8c58463` | MIT (project-original) |
| `sfx_ui_click.wav` | UI 按钮轻点击音效 | 0.14s | 否 | `78a67e86` | MIT (project-original) |
| `sfx_footstep_snow_01.wav` | 雪地脚步变体 1 | 0.24s | 否 | `e6f59fe1` | MIT (project-original) |
| `sfx_footstep_snow_02.wav` | 雪地脚步变体 2 | 0.24s | 否 | `f44884dd` | MIT (project-original) |
| `sfx_footstep_snow_03.wav` | 雪地脚步变体 3 | 0.24s | 否 | `bee010b7` | MIT (project-original) |

### 6. 已入库飘雪与节日灯光补充包：`pixelive_p02_weather_lighting_v1`（#11）

| 字段 | 记录 |
|---|---|
| 整合包 | `pixelive_p02_weather_lighting_v1.zip`（130,952 字节，SHA-256：`58804b8ae66203fbecaf268742f807ce55a1469c32791d30b3efbd8b28aa6d7c`） |
| 落位路径与状态 | 已导入 11 张运行时 PNG 至 `client/Assets/Pixelive/Art/`（`Decals/` 3、`Lights/` 2、`Props/` 4、`VFX/` 2；未导入 `Previews/`；全部经 Git LFS 追踪并保留配对 `.meta`） |
| 作者 / 来源 | Pixelive 项目组原创程序化生成（`Python 3.13 + Pillow 11.1.0`；无外部素材输入、无 AI 图像模型参与） |
| 许可版本 | `MIT (project-original)`，随仓库根目录 `LICENSE`（MIT）提供 |
| 署名要求 | 随仓库 `LICENSE` 保留版权与许可声明，无额外第三方署名义务 |
| 灯光与粒子规格 | `Global Light 2D`：`#A9BFE0` 强度 `0.72` 覆盖全部 6 层；路灯/暖炉/圣诞树/木屋暖光 Point Light2D 与地面光斑/接触阴影；三层飘雪总预算 `<= 91` 活跃粒子（远 45 / 中 30 / 近 16）；已随 `8e7a515` 通过 Unity 批处理运行 `PixeliveP02AssetImporter.ConfigureAll` 完成 3 张新表切片并刷新 `PixeliveArtCatalog.asset` |

### 7. 已评估但未采纳 / 未入库的外部候选

| 候选素材 | 原链接 | 许可版本 | 结论与说明 |
|---|---|---|---|
| PtDesigns Winter Holidays（Snowy Village Foundations / Christmas Market Square） | https://ptdesigns.itch.io/winter-holidays-pixel-art-props-tiles | CC0 1.0 Universal | 包内明确标注 `"Designed by PtDesigns, Packaged with AI tools."`；因深色高频写实风与 64×32 Q 版像素体量/画风冲突、CM 道具存在半透明边缘及 4:1 细节塌陷，**未采纳**（仅作构图/品类参考，未入库） |
| Kenney Isometric Blocks | https://kenney.nl/assets/isometric-blocks | CC0 1.0 Universal（无生成式 AI） | 仅作灰盒/占位参考，**未入库** |
| Kenney Isometric Prototypes Tiles | https://kenney-assets.itch.io/isometric-prototypes-tiles （旧 `kenney.nl` 与 `kenney.itch.io` 链接已 404） | CC0 1.0 Universal（无生成式 AI） | 仅作灰盒/动作参考，**未入库** |

### 8. 裁缝店分层角色素材：`Tailor46V3`

| 字段 | 记录 |
|---|---|
| 来源包 | 工程外原型 `Tailor46V2` 分层包，叠加 Item 48 `TailorV3/assets_v3`：24 张四向男发、2 张无文字半身头像；背景仍为 1672×941 裁缝铺室内图 |
| 落位路径 | `client/Assets/Pixelive/Resources/Tailor/Layers/` 分层 PNG；`Resources/Tailor/Ui/ui_backdrop.png`、`avatar_male.png`、`avatar_female.png` |
| 构成 | 冬野 `m_*`、小莓 `f_*` 分体/分脸/分款发型帽子发饰服装鞋子；眼镜、背饰、围巾、发色为 `u_*` 通用层。V3 男发坐标按 `override_manifest.json` 对齐；帽子 z=80 高于发型 z=60 |
| 作者 / 来源 | Pixelive 项目组裁缝铺原型分层导出，V3 男发与无文字头像由 Item 48 交付包提供 |
| 许可版本 | `MIT (project-original)` |
| 修改范围 | 未改像素；V3 男发覆盖旧四向图层并更新锚点；头像去字后入库 |
| 待对齐 | 仅含四向待机分层，小镇行走暂用朝向匹配的待机合成。若帽子与新男发在个别朝向仍互相穿插，按实拍缺口记录，不阻塞可玩交付 |

### 9. 后续新增素材登记模板

| 素材包 / 资源 | 作者 | 原链接 | 许可版本 | 署名要求 | 修改范围 | 本地路径（`.meta` 配对） | 分发策略（Git/LFS 或 `ExternalArt` 忽略） | 审核人 / 日期 |
|---|---|---|---|---|---|---|---|---|
| `<名称>` | `<作者/团队>` | `<URL 或原创脚本说明>` | `<SPDX/协议版本>` | `<无 / 需署名文本>` | `<未修改 / 具体修改>` | `<client/Assets/...>` | `<可再分发（LFS）/ 受限（client/Assets/ExternalArt/）>` | `<待填>` |
