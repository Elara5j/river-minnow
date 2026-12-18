# 《小溪游鱼》Unity 原型

一条小鱼在河道/水底游过五段剧情的 3D 漫游原型。PC 键鼠 / 手柄直接可玩；Android（PICO）OpenXR 配置与 APK 已出包。参赛定位：**最佳沉浸内容创作**（Unity OpenXR SDK，全沉浸式体验）。

## 一、环境
- Unity / 团结引擎：2022.3.62f3c1
- 渲染管线：内置管线（Built-in），自定义 shader（`Assets/Art/Shaders`）
- 输入：Input System 1.7.0（PC 键鼠 + 手柄），XR 走 OpenXR 直读手柄
- 平台：Windows 编辑器 / 打包可直接运行；Android（PICO）OpenXR 配置已落盘，APK 已出包（真机实测待连头显）

## 二、打开工程
1. Unity Hub 添加本文件夹 `E:\fish`，等待包解析完成。
2. 顶部菜单 **Fish → ① 生成完整世界场景**，自动搭建 `Assets/Scenes/Main.unity` 并加入构建设置。
3. 点 **▶ Play** 即可在电脑上玩；也可用 **Fish → ② 打开主场景** 直接打开。
4. **Fish → ④ 拍摄场景预览**：沿河道拍 5 张截图到 `Assets/Proof`，用于核对地形、道具、光照、着色器。

## 三、PC 键鼠操作

| 操作 | 按键 |
|---|---|
| 前进 / 后退 | W / S（或 ↑ / ↓） |
| 左移 / 右移 | A / D（或 ← / →） |
| 上浮 | 空格 |
| 下潜 | C 或左 Ctrl |
| 加速 | 左 Shift |
| 第一 / 第三人称切换 | V |
| 与 NPC 小鱼对话 | E（手柄西键） |
| 记忆相册 / 成就面板 | Tab 循环切换（相册 → 成就 → 关闭） |
| 转向 | 鼠标移动（Esc 释放光标，左键重新锁定） |
| 手柄 | 左摇杆移动 / 右摇杆视角 / A 上浮 / B 下潜 / RT 加速 / Y 对话 |

> **第一 / 第三人称按 V 切换**，两种视角明确区分：
> - **第三人称**：相机在鱼身后上方跟随，能看到自己鱼身摆尾；视场角较窄（62°），碰撞时相机自动拉近。
> - **第一人称**：视点贴到鱼头前方的鱼眼位置，鱼身模型完全隐藏，视场角更宽（68°），更贴近沉浸游动；冲刺时两种视角视场角都会略微扩大。
> - 右下角持续显示当前视角模式；切换时相机平滑过渡，不会硬跳。

### 鱼身动画
- 玩家鱼与背景鱼群都带无骨骼摆尾动画：顶点叠加正弦波，越靠尾部摆幅越大。
- 摆尾节奏跟随游速：游得越快尾巴摇得越快、摆幅略增；静止时是轻柔的呼吸式摆动。

## 四、剧情流程
五章共 **35 片光屑**（每章 7 片）、五道光门；另含 **20 处溪声（支线旁白）**、**15 个隐藏秘密**、**5 条剧情 NPC + 3 只支线迷途小鱼**，共 **9 项成就**：

1. **溪源 · 初醒**（7 片）
2. **石涧 · 逆流**（7 片）
3. **深潭 · 微光**（7 片，水母灯影）
4. **沉木 · 旧梦**（7 片）
5. **汇流 · 归海**（7 片，抵达河口结局）

- 每章集齐光屑后对应光门开启，穿门进入下一章；第五章抵达河口播放结局。
- **溪声**：散布两岸的光点，游近触发一句旁白并收入相册，不卡章节推进。
- **隐藏秘密**：藏在两岸死角、贴近河床的贝壳 / 海星，需要主动绕过去找；捡到计入秘密相册，不计入主线开门。
- **剧情 NPC 小鱼**：每章沿途一条，外形比普通鱼群更大、体色更特别并带头顶暖金光环；靠近后按 **E**（手柄西键）与其对话，首次交谈收入相册。
- **支线 · 迷途小鱼归队**：第 2~4 章两岸偏下藏着 3 只与鱼群走散的小鱼（青绿色光环），游近按 E 对话；找齐 3 只解锁支线成就「迷途归队」。右上 HUD 显示「迷途小鱼 x/3」进度。
- **成就**：随章节推进、光屑 / 秘密 / 支线收集度、结局自动解锁，顶部弹出提示；按 **Tab** 在记忆相册 ↔ 成就面板 ↔ 关闭之间循环切换。
- 完整流程正常节奏约 **10–15 分钟**，冲刺可更快。
- 河道范围：Z 从 -22 到 250，河宽由溪源约 9.5 米放宽到河口约 25 米。

### 成就清单
| 成就 | 解锁条件 |
|---|---|
| 初入溪流 | 穿过第一章 |
| 石涧穿行 | 穿过第二章 |
| 深潭微光 | 穿过第三章 |
| 沉木往事 | 穿过第四章 |
| 汇入大水 | 看完结局 |
| 拾贝者 | 捡到 5 个隐藏秘密 |
| 秘密收藏家 | 捡齐全部 15 个隐藏秘密 |
| 光屑集齐者 | 捡齐全部 35 片光屑 |
| 迷途归队 | 找到 3 只迷路的小鱼 |

### 场景装饰（程序化生成）
- **水草三类形态**：长条海带、丛生蓬草、宽圆叶水草；配色含深绿、嫩绿、黄绿、墨绿、紫红藻、青蓝六种，按章节随机混合。
- **鱼种 8 种**：银白修长、青蓝扁宽、橙红圆胖、橄榄绿、粉紫斑点、灰蓝等，体型分标准/修长/圆胖/扁宽，花纹分条纹/斑点/纯色；鱼群内混色混体型，另有零星巡游大鱼点缀层次。
- 岩石、水草、珊瑚、贝壳、海星全部贴合河床高度摆放；大型岩石与高草避让河心主游道，两岸加密，避免挡住行进路线。

## 五、PC 打包产物
- 已验证可运行：`Build\Windows\RiverMinnow.exe`（同目录含 UnityPlayer.dll 与数据目录，整体拷走即可）。
- 命令行打包：
  ```
  Unity.exe -batchmode -quit -projectPath E:\fish -executeMethod AutoBuild.BuildWindows
  ```
- 首次打包若报 "OpenXR Settings found in project but not yet loaded"，先执行一次 `AutoBuild.InitXRSettings` 生成 OpenXR 设置资产，再打包（已内置在 BuildWindows 流程中）。

## 五-B、Android（PICO）打包产物
- 已出包：`Build\Android\RiverMinnow.apk`（约 42 MB，arm64-v8a，minSdk 26，包名 `com.student.riverminnow`，应用名「小溪游鱼 River Minnow」，**Release 自定义签名**）。
- 命令行打包：
  ```
  Unity.exe -batchmode -quit -projectPath E:\fish -executeMethod AutoBuild.BuildAndroid
  ```
- 应用图标：正式美术图 `Assets/Generated/Textures/AppIcon_1024.png`（1024×1024，低多边形银青蓝小鱼），已挂到 Android 主图标槽。
- 宣传海报：`Publish/Poster_3x4.png`（3:4 竖版，参赛详情页 / 宣传用）。
- APK 已用自定义 Keystore **Release 签名**（证书 CN=RiverMinnow）。Keystore 存工程外 `E:\fish-Secrets\`，密码不随源码入库；**后续所有版本必须沿用同一证书**，并递增 versionCode。

## 六、脚本结构
| 目录 | 脚本 | 作用 |
|---|---|---|
| Art | MeshForge | 程序化生成地形/鱼/水草/岩石/光门等网格 |
| Art | RiverProfile | 河床高度、河宽、水流、边界 |
| Art | SwimmingFish | 无骨骼摆尾动画，节奏与幅度跟随游速 |
| Audio | AudioDirector | BGM / 环境音调度 |
| Audio | AudioSynth | 纯代码合成音频，无外部音频文件 |
| Fx | CausticsDrift / LightShaftDrift / MoteField | 焦散、光柱、微粒 |
| Fx | JellyDrift / SchoolWander | 水母、背景鱼群 |
| Fx | UnderwaterPostFX | 水面波纹 + 暗角后处理 |
| Game | FishPlayer | 游动、转向、上下潜、体力、键鼠/手柄/XR 输入 |
| Game | CameraRig | 第一/第三人称相机：第三人称后上方跟随（碰撞拉近）、第一人称鱼眼前置视点，FOV 与模型显隐切换 |
| Game | MRModeController | 沉浸水底 / MR 透显叠加双模式：关后期与雾、隐藏封闭背景、相机背景透明、反射调用 PICO 透显接口 |
| Game | ChapterDirector | 章节推进、光屑/秘密/NPC 接线、成就判定、开门、结局 |
| Game | MemoryShard | 可拾取光屑 |
| Game | StreamWhisper | 溪声支线旁白气泡，靠近触发、不计入收集 |
| Game | SecretFind | 隐藏秘密拾取（贝壳 / 海星），计入秘密相册 |
| Game | NpcTalk | 可对话 NPC / 支线迷途小鱼，靠近按 E 交谈、首次收入相册，标记支线进度 |
| Game | GateRing | 光门与屏障 |
| Game | HudController | 标题卡、目标、提示、收集 / 秘密 / 支线计数、成就面板与解锁提示、结局 UI |
| Game | WorldPlan | 章节、光屑 / 溪声 / 秘密 / NPC / 迷途小鱼位置与文案、成就数据 |
| Editor | WorldBuilder | 一键生成世界场景 |
| Editor | SceneKit | 网格/材质/纹理落盘 |
| Editor | SceneProof | 场景预览与自检 |
| Editor | AutoBuild | 无头构建入口（初始化 XR / 打包 Windows 与 Android） |

## 七、接 PICO 一体机

### 已自动配置（`Assets/XR/`，菜单 Fish → ⑦ 配置 PICO / OpenXR）
- **Loader 注册**：Standalone 与 Android 两个平台都注册了 `OpenXRLoader`（`XRGeneralSettingsPerBuildTarget.asset`）。
- **Android 交互配置**：已启用 Oculus Touch 兼容 Profile、Khronos Simple Controller Profile、手部追踪子系统（`OpenXR Package Settings.asset`）。
- **Android PlayerSettings**：包名 `com.student.riverminnow`、Min SDK 26、ARM64、IL2CPP、后台运行。
- **手柄输入**：`FishPlayer.ReadXRMove` 读取左右手设备——左手柄摇杆游动，扳机加速，A 上浮 / B 下潜；视角由头显转向决定。PC 键鼠与手柄路径为独立分支，未改动。

### 真机剩余步骤
1. APK 已在本机出包（`Build\Android\RiverMinnow.apk`）；头显开启开发者模式、USB 连电脑，安装到 PICO 4 / 4E 实测。
2. 真机实测：头显转向、左手柄游动/加速/上下潜是否正常；若 Oculus Touch 兼容 Profile 识别不到手柄，再安装 PICO Unity Integration SDK 并在 XR Plug-in Management 里挂 PICO Loader。
3. 裸手追踪：已引入 `com.unity.xr.hands`，真机需在手部追踪骨架里挂手部交互组件。

> 说明：当前为最简 XR 方案——相机直接挂在玩家鱼身上，头显追踪由 OpenXR 应用；未搭建标准 XRI 左右手手柄模型，输入走 `InputDevices` 直读，不依赖 XRI 交互层。

## 七-B、MR 透显（混合现实）模式

工程默认是**全沉浸水底**；另提供 **MR 透显叠加模式**：真实环境从透明背景透出，虚拟的鱼、水草、光屑、NPC 叠加在真实空间之上。两套模式可切换，PC 键鼠/手柄路径不受影响。

### 已在工程内落地（`Assets/Scripts/Game/MRModeController.cs`）
- **双模式**：`Immersive`（沉浸水底，默认）/ `MixedReality`（透显叠加）。PC 运行时按 **M** 预览切换。
- **MR 模式自动处理**：关闭水下后期与水下雾、隐藏天空穹顶 / 河床 / 水面三个封闭背景物体、相机改为纯黑背景且 Alpha=0（透明通道透出真实环境）、关闭相机 HDR。
- **透显接口**：通过反射调用 PICO `PassthroughFeature.EnableSeeThroughManual(bool)`；未安装 SDK 的编辑器 / PC 构建会静默降级，不编译报错；应用从后台恢复时在 MR 模式下重新开启透视。
- **启动模式**：挂在 Main Camera 上的 `MRModeController.startMode` 决定真机启动进入哪种模式；默认 `Immersive`。

### 真机开启 MR 透显（需手动，PC 编辑器看不到真实透视）
1. **安装 PICO Unity SDK**：Package Manager → `+` → Add package from git URL，填入
   `https://github.com/Pico-Developer/PICO-Unity-SDK.git?path=/XR#main`
2. 打开 **Edit → Project Settings → XR Plug-in Management → OpenXR → Feature Groups**，勾选 **OpenXR Passthrough**。
3. 确认主相机 Clear Flags = Solid Color、Background RGBA 全 0（脚本 MR 模式已处理）；场景内后处理与 HDR 已关闭（脚本 MR 模式已处理）。
4. **设备要求**：支持彩色透视的 PICO 机型（Neo3 Pro Eye / PICO 4 Pro / PICO 4 Ultra 等），系统版本 5.7.0 及以上；普通 4 / 4E 无透视摄像头，无法开启透显。
5. 真机验证：真实环境是否透出、虚拟鱼与装饰是否稳定叠加；若接口未命中，检查 SDK 是否安装、Passthrough 勾选是否生效。

### 限制与注意
- MR 模式下不再是封闭水底，真实房间会作为背景透出；水底河床、水面、穹顶在该模式被隐藏。
- 完整透显效果只能在支持透视的真机上验证，PC 编辑器 / 普通 PC 包无法看到透视画面。

## 七-C、赛道定位对照（重要）

PICO Space Program 2026 三条赛道与本工程的对应关系（依据官方文档与参赛官网）：

| 赛道 | 技术栈 / 引擎 | 形态 | 本工程是否符合 |
|---|---|---|---|
| 最佳 PICO Spatial 空间应用 | Spatial SDK（Kotlin），原生 | 原生空间体验 | 否 |
| 最佳 Unity 空间应用（Unity Spatial） | **PICO Unity SDK（`com.bytedance.pico.xr` + SpatialAdapter），仅支持 Unity 6000.0 / 6000.3** | 多窗口空间应用，嵌入简单 3D，由 SpatialEngine 统一渲染，MR 叠加 | **否**：本工程为 Unity 2022.3.62、Unity OpenXR 包、Unity 独立渲染的全沉浸 3D 漫游 |
| 最佳沉浸内容创作 | Unity / Unreal OpenXR SDK，Unity 2022.3.15f1 及以上 | 全沉浸式体验、复杂 3D 场景 / 动画 / 粒子 | **是**：与本工程路线一致 |

- **最终定位（已定）**：本作品按 **「最佳沉浸内容创作」（Unity / Unreal OpenXR SDK，全沉浸式体验）** 赛道提交。当前工程为 Unity 2022.3.62 + Unity OpenXR 包，全沉浸水底 3D 漫游，与该赛道技术要求一致。
- **不投 Unity 空间应用赛道的原因**：PICO Spatial 模式只支持 Unity 6000.0 / 6000.3，且需 PICO SDK SpatialAdapter、由 SpatialEngine 统一渲染、多窗口空间应用形态；当前 2022.3 工程无法在本工程内直接切换到该模式。
- **现有交付物可直接用于本赛道**：Android APK、10–15 分钟流程、光屑收集 / 隐藏秘密 / NPC 对话 / 支线 / 成就、第一/三人称、图标与海报。

## 八、备注
- 网格、材质、纹理全部代码生成，落盘到 `Assets/Generated`，打包不会丢。
- 当前为内置管线；若后续切 URP，需把自定义 shader 迁到 URP 版本。

## 九、参赛提交清单（最佳沉浸内容创作 / OpenXR 赛道）

### 已就绪（VibeLab 上传材料，均在 `Publish/`）
- [x] 应用图标 `Publish/AppIcon.jpg`（1024×1024，jpg，≤4MB）；工程内挂槽版本 `Assets/Generated/Textures/AppIcon_1024.png`
- [x] 宣传海报 `Publish/Poster_16x9.jpg`（16:9，2560×1440，jpg，≤5MB，上传用）；竖版备用 `Publish/Poster_3x4.png`
- [x] 详情截图 `Publish/Screenshots/shot_01~06.jpg`（6 张，16:9，2560×1440，≤5MB）
- [x] 应用描述 `Publish/Description.md`（995 字符，Markdown，≤1000）
- [x] Android APK `Build/Android/RiverMinnow.apk`（arm64-v8a，Release 签名，已含新图标与 MR 控制器）
- [x] Windows 可玩包 `Build/Windows/RiverMinnow.exe`（与当前工程一致）
- [x] 本地 git 仓库已初始化并提交（远程待建）

### 需手动完成
- [x] **GitHub 远程仓库**：已推送公开仓库 `https://github.com/Elara5j/river-minnow`（默认分支 main，SSH 通道）；Commit ID 以 `git rev-parse HEAD` 为准。
- [ ] **VibeLab 上传**：developer-cn.picoxr.com/vibelab/myapp 新建作品表单，填 GitHub 仓库地址 + 完整 Commit ID、技术栈 Unity、分类 Game、标签、版本号，上传海报 / 截图 / 图标 / 描述；Unity 作品由平台拉取 GitHub 代码做打包验证后再人工审核。作品描述开头必须加「【PICO Space Program 参赛作品】」。
- [ ] **官网表单**：spaceprogram-cn.picoxr.com 由组长填写手机号、作品名、GitHub 链接、是否已传 VibeLab。
- [ ] **演示视频**：录一段完整流程（开场 → 收集 / 对话 / 秘密 → 结局），上传到 VibeLab / 表单。
- [x] **Release 签名**：已生成 Keystore 并配置到打包流程，APK 为 Release 签名（见上）。
- [ ] **真机实测**：连 PICO 设备验证头显转向、手柄游动 / 加速 / 上下潜；必要时安装 PICO Unity Integration SDK 并挂 PICO Loader。

### 关键时间
- 作品提交截止：**12 月 19 日 09:00**；截止后锁定最终版本。
