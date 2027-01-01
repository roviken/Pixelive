# Town8 第四批方向修订

在仓库根目录运行以下命令。生成器读取项目 V3 Tailor/Layers 原图和 PixeliveTailorLayers.cs。验证器还读取 art/TownV2/03-full 作为只读基线。本次环境为 Python 3.13.5 和 Pillow 11.1.0。

    python -B art/TownV3/build.py
    python -B art/TownV3/verify.py

交付目录为 04-facing/Town8，含 manifest.json 和 82 张 RGBA 图集。游戏中沿用 Resources/Town8 加载，接入时保留已有 Unity .meta。96×144 每格，脚底 (48,132)，144 PPU，周期 0.45，待机 4 fps。行序 N NE E SE S SW W NW，列序 walk0–7 idle0–3。

04-facing 下 coverage.txt 列出图集与 SHA-256，mirror.csv 按 82 项、3 对方向列出同帧对比。defaults、m、f 的 PNG 及 walk/idle GIF 分别展示男女默认和两组各六套同编号穿搭。m-stride.png 与 f-stride.png 行序 NE NW E W SE SW，横向 8 个步相。

第 0 帧角色自身右脚前伸，左臂向前，第 4 帧换侧。肩髋沿朝向的垂线投影，远臂先于衣身绘制，近腿挡住后靴。发夹固定在人物右侧，西向藏于头后，背包、围巾和近肩按视角处理遮挡。帽子、发型和背包使用项目原有侧视素材，正侧方向分别读取 1 和 3。生成器没有整格翻转。配件沿用原项目的四向画稿，斜向结合投影和遮挡调整。

2,952 对单格中，旧版 2,448 对完全镜像。新版完全镜像 36 对，均为 f_hat_1、f_hat_3、m_hat_3 左右侧视素材。另 432 对发夹只显示一侧，72 对背斜眼镜两侧均空。其余 2,424 对中 126 对平移一像素即可重合，见 shift_only 列，主要为帽子、侧发和耳朵。没有给这些自然对称素材添加噪点。12 套身体、鞋、外衣合成各方向均有八种行走姿态。验证器核查旧版哈希并从源重新绘制西三向第 0、2、4、6 帧比对。

本次仅检验离线图集与预览。未在 Windows Unity 或真实 WebGL 运行新版，未穷举所有混搭。
