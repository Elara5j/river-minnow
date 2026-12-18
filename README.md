# 小溪游鱼 River Minnow

治愈系水底 3D 漫游原型：扮演小鱼溯溪五段溪流，收集光屑、探寻秘密、与特色小鱼对话，完成归队支线并解锁成就，完整流程约 10–15 分钟。参赛定位：**最佳沉浸内容创作**（OpenXR 全沉浸式体验）。

## 环境
- Unity / 团结引擎 2022.3.62f3c1，内置管线，Input System 1.7.0
- PC 键鼠 / 手柄 / PICO 头显（OpenXR）均可操作

## 打开工程
1. Unity Hub 添加本文件夹 `E:\fish`，等待包解析完成。
2. 菜单 **Fish → ① 生成完整世界场景**，自动搭建主场景并加入构建设置。
3. 点 ▶ Play 即可游玩。

## 操作

| 操作 | 键鼠 | 手柄 |
|---|---|---|
| 移动 / 转向 | WASD / 方向键 + 鼠标 | 左摇杆移动，右摇杆视角 |
| 上浮 / 下潜 | 空格 / C 或左 Ctrl | A / B |
| 加速 | Shift | RT |
| 切视角 | V | — |
| 对话 | E | Y |
| 相册 / 成就 | Tab | — |

- 第一 / 第三人称按 V 切换：第三人称跟随可见摆尾；第一人称贴近鱼眼、鱼身隐藏、视场更宽。

## 玩法流程
五章共 35 片光屑（每章 7 片），集齐开门进入下一章：

1. 溪源·初醒 → 2. 石涧·逆流 → 3. 深潭·微光 → 4. 沉木·旧梦 → 5. 汇流·归海（结局）

- **收集**：35 光屑、20 处溪声旁白、15 个隐藏秘密（贝壳 / 海星）。
- **NPC**：每章一条特色剧情小鱼（暖金光环），靠近按 E 对话；2–4 章另有 3 只支线迷途小鱼（青绿光环），找齐解锁支线成就。
- **成就**：共 9 项，随章节、收集、支线与结局自动解锁，Tab 查看。

## 打包产物
- Windows：`Build\Windows\RiverMinnow.exe`，整体拷走可运行。
- Android（PICO）：`Build\Android\RiverMinnow.apk`，arm64-v8a，minSdk 26，Release 签名，包名 `com.student.riverminnow`；已复制一份到仓库 `releases/RiverMinnow_v1.0.0.apk` 供下载。
- 命令行打包：`Unity.exe -batchmode -quit -projectPath E:\fish -executeMethod AutoBuild.BuildWindows`（或 `BuildAndroid`）。

## 其他
- 另有沉浸 / MR 透显双模式，PC 按 M 预览切换；真机透显需支持彩色透视的 PICO 机型并安装 PICO SDK。
- 网格、材质、纹理、音频均由代码程序化生成，落盘到 `Assets/Generated`，打包不会丢。
- 提交素材在 `Publish\`：图标、16:9 海报、7 张 2K 截图、应用描述、填报备忘。

## 参赛信息
- 仓库：https://github.com/Elara5j/river-minnow（main 分支）
- 赛道：最佳沉浸内容创作（OpenXR 全沉浸）
