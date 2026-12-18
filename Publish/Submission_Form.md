# 参赛提交填报备忘（最佳沉浸内容创作 / OpenXR 全沉浸）

## 一、GitHub（已推送）

- 仓库地址：`https://github.com/Elara5j/river-minnow`（公开，SSH 推送）
- 完整 Commit ID：在 `E:\fish` 执行 `git rev-parse HEAD`，复制完整 40 位 ID 填入；每次改代码后以最新提交为准。
- 当前已推送提交：`4f31314a5b9d272e49864e265560f0f11228e68c`（tag `v1.0.0`）
- 安装包：`releases/RiverMinnow_v1.0.0.apk`（Release 签名，arm64-v8a，minSdk 26，versionCode 1，包名 `com.student.riverminnow`）
  - 网页入口：`https://github.com/Elara5j/river-minnow/blob/main/releases/RiverMinnow_v1.0.0.apk`
  - 直链：`https://raw.githubusercontent.com/Elara5j/river-minnow/main/releases/RiverMinnow_v1.0.0.apk`

> 本仓库为公开，无需 Deploy Key。

## 二、VibeLab 表单（https://developer-cn.picoxr.com/vibelab/myapp ）

> 关键：技术栈选 **「其他」**，自定义名称填 `OpenXR`。平台仅对 Android Spatial / Unity 类型跑 Gradle 自动打包校验；本工程为 Unity 2022.3，未导出 Unity 6 Gradle 工程，选「其他」后只走人工审核，不再触发自动打包。

| 字段 | 填写内容 |
|---|---|
| 作品名称 | 小溪游鱼 River Minnow |
| 一句话简介 | 治愈系水底 3D 漫游，扮演小鱼溯溪五段溪流，收集光屑、探寻秘密、与特色小鱼对话并解锁成就，约十到十五分钟。 |
| 应用简介 | 复制 `Publish/Description.md` 全文（开头已含参赛标记「【PICO Space Program 参赛作品】」，999 字符） |
| GitHub 仓库地址 | 见上方第一步 |
| GitHub Commit ID | 见上方第一步 |
| 仓库可见性 | 公开 |
| 技术栈 | **其他**（自定义输入 `OpenXR`，≤10 字符） |
| 内容分类 | 游戏 |
| 特性标签 | 支持手柄 |
| 版本名称 | V1.0.0 |
| 版本说明 | 首版参赛作品。五章溪流漫游：溪源初醒、石涧逆流、深潭微光、沉木旧梦、汇流归海；收集 35 片光屑、20 处溪声、15 个隐藏秘密；5 条剧情 NPC 小鱼对话、3 只支线迷途小鱼归队；9 项成就；支持第一/第三人称切换；PC 键鼠、手柄与 PICO 头显均可操作。安装包见仓库 releases 目录。 |
| AI IDE / 创作工具 | Trae CLI |
| 主要 AI 模型 | 按实际所用模型选择；无对应项可自定义输入 |
| 联系邮箱 | 本人常用邮箱（收审核通知） |
| 审核备注（选填） | OpenXR 全沉浸 3D 漫游；Release APK 在仓库 releases/RiverMinnow_v1.0.0.apk，可下载安装至 PICO / 安卓设备。 |

### 上传素材（本地路径，均在 `E:\fish\Publish\`）

| 物料 | 文件 | 规格 |
|---|---|---|
| 作品图标 | `AppIcon.jpg` | 1024×1024，jpg |
| 宣传海报（必填） | `Poster_16x9.jpg` | 16:9，2560×1440，jpg |
| 详情截图（必填） | `Screenshots\shot_02_rapids.jpg`、`shot_03_pool.jpg`、`shot_06_gate.jpg`、`shot_07_topdown.jpg`、`shot_08_firstperson.jpg`、`shot_09_side.jpg`、`shot_10_npc.jpg`（7 张） | 16:9，2560×1440 |
| 详情视频（选填） | 暂无；如需可录开场→收集/对话/秘密→结局片段，mp4 ≤500MB | 1080p/1440p |

## 三、官网表单（https://spaceprogram-cn.picoxr.com ，组长一人填）

| 字段 | 填写内容 |
|---|---|
| 手机号 | 报名时填写的 11 位手机号 |
| 作品名称 | 小溪游鱼 River Minnow（须与 VibeLab 完全一致） |
| 对应 GitHub 链接 | `https://github.com/Elara5j/river-minnow` |
| 是否已提交 VibeLab | 是（VibeLab 提交审核后再选「是」） |

## 四、注意事项
- 截止 **12 月 19 日 09:00**，之后锁定版本；后续若改代码，要递增 versionCode 并沿用同一 Release 证书。
- 提交顺序：先 VibeLab 提交审核，再回官网表单确认；只填官网不算参赛完成。
- 若后续升级到 Unity 6000.x 并导出 Android Gradle 工程，可再把技术栈改回 Unity 走自动打包校验。
