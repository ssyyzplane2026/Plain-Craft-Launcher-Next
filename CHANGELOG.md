# Next Craft Launcher 更新日志

本文件记录 Next Craft Launcher 的正式发布版本。版本号遵循 `主版本.次版本.修订号`。

---

## [1.0.0] — 2026-12-05

首个正式版本。基于 **Plain Craft Launcher (PCL)** 二次开发，保留 PCL 原版界面与「原汁原味」的下载体验，新增全地区可用的游戏下载、联机与一键开服能力，并实现环境依赖的自动安装。

### ✨ 新增功能

#### 全地区多源游戏下载（参考 PCL CE，**不含任何地区限制**）
- **游戏本体**：正式版 / 快照版 / 远古版等全部分组，带版本数量统计；官方源、BMCLAPI、MirrorZ、MCIM、8mi 等多源自动回退，任一源不可用自动切换。
- **安装包（9 类）**：OptiFine、Forge、NeoForge、Cleanroom、Fabric、Legacy Fabric、LabyMod、LiteLoader 等，按各上游真实 API 返回结构解析。
- **社区资源**：模组、整合包、材质包、资源包、光影、世界（地图）、收藏夹；世界/地图走 CurseForge 地图分类镜像。
- 下载内容统一落到 D 盘 `Downloads`，收藏夹本地持久化，支持下载、打开来源页、加入/取消收藏、刷新。

#### 联机
- **PCL CE 风格全地区联机**：EasyTier 2.6.4 + 公共节点、Scaffolding 房间码（`U/XXXX-XXXX-XXXX-XXXX`）、「优先直连 / 低延迟」连接策略。
- **Terracotta 联机**：开房、加入房间、Minecraft LAN 广播（`224.0.2.60:4445`）。
- **「设置 → 联机」选项卡**：联机身份、连接选项、公共节点、一键开服默认值、运行环境检测、快捷操作（测试下载源、打开工具目录、自动安装/修复环境）。

#### 一键开服
- 服务端创建、下载安装、启动、停止与控制台输出。
- 支持 Vanilla / Forge / NeoForge / Fabric 等类型，可配置版本、内存、端口、正版验证与 Java 路径；自动检测可用 Java。

#### 自动环境与依赖安装
- `Install-Environment.ps1`：自动安装 JRE 21、Terracotta、EasyTier、`Packet.dll`、.NET SDK 与 net48 引用程序集，**能装在 D 盘的都装在 D 盘**（`tools/` 下）。
- `Run-Launcher.cmd`：一键启动。

#### 品牌与界面
- 名称统一为 **Next Craft Launcher**，窗口标题与左上角标识改为 **NCL**。
- 开屏图标与 exe 程序图标由「PCL」重绘为「NCL」（保留原有 10 种尺寸帧）。
- 关于页加入 **ssyyzplane2026** 的二次开发署名与头像，同时完整保留 PCL 原作者（龙腾猫跃）署名、协力开发者署名与赞助链接。

### 🐛 修复与工程化
- 修复程序集改名后动态 XAML 仍引用旧程序集名 `Plain Craft Launcher 2` 导致的 `XamlParseException` 运行时崩溃。
- 修复 SDK 风格工程通配误编译废弃控件 `MySliderDot` 造成的编译阻塞，改用显式 `Compile` / `Page` 清单。
- 恢复被硬编码隐藏的联机入口与设置页内「联机」子选项卡。
- 修正多处上游真实 API 结构：NeoForge（BMCLAPI `files`）、Legacy Fabric（`JArray`）、OptiFine（`/optifine/{mc}/{type}/{patch}`）、Fabric、LabyMod（`labyModVersion`）、CurseForge 地图分类。
- 移除「网络联机」页底部的「示例文本」占位行。
- 解除了上游的地区下载限制（`RestrictMcDownload`），未移植 PCL CE 的 `RegionPolicy`。

### 📦 发布形态
- **`Next Craft Launcher.exe` 为单文件绿色版**：所有托管 DLL（Newtonsoft.Json、NAudio、MeloongCore、PCLCS 等）、皮肤模板、帮助文档、Forge 安装器 jar 与 native `libwebp.dll` 均已嵌入 exe，运行时按需释放，无需附带任何依赖文件。
- 运行时会在 exe 同级目录自动创建 `PCL\` 文件夹，用于存放日志、设置与释放的 native DLL。
- 无需安装，双击即用；需要 **.NET Framework 4.8**（Windows 10/11 通常已自带）。

### ⚠️ 已知限制
- 本次验证为编译级 + 单文件独立启动级验证，**未进行 GUI 全量回归与真实双客户端跨地区联调**；联机效果依赖 EasyTier / Terracotta 公共节点的可用性。
- 沿用 PCL 上游开源构建设定：首次启动会弹出「开源版本说明」。正版登录（微软 Client ID）、CurseForge API Key、更新与联网通知等功能需自行申请密钥并填入 `ModSecret.vb`；主题切换、百宝箱为上游赞助限定功能。
- 仅面向 Windows 平台。

### 🔐 校验信息
| 项目 | 值 |
| --- | --- |
| 文件 | `Next Craft Launcher.exe` |
| 大小 | 5,834,240 字节 |
| SHA-256 | `78487940E04685AEC65671EA4BCAEED2A59786547A8525C4FFBA343AD6C1BAD1` |

```powershell
Get-FileHash "Next Craft Launcher.exe" -Algorithm SHA256
```

### 📄 许可
- 本项目**新增代码**：[Apache License 2.0](LICENSE)（`LICENSE`）。
- **源自 PCL 的代码**：仍受《PCL 分发有限许可》与《**PCL 存储库合理使用指南**》约束（原文见 `LICENCE`，履行说明见 `NOTICE`），**未**被重新授权为 Apache-2.0。
- **MeloongCore**：其自带 Apache-2.0 许可。
- 本作品为第三方二次创作，与 PCL 官方无隶属关系；名称条款（《指南》重度使用条款第 2 条）的差异已在 `README.md` 与 `NOTICE` 中如实标注。

### 🙏 致谢
- [Meloong-Git/PCL](https://github.com/Meloong-Git/PCL) — 龙腾猫跃，界面与内核基础
- [PCL-Community/PCL-CE](https://github.com/PCL-Community/PCL-CE) — 多源下载与 EasyTier 联机设计参考
- [Axolotl-Launcher/Axolotl](https://github.com/Axolotl-Launcher/Axolotl) — Terracotta 联机与一键开服设计参考
- 二次开发：ssyyzplane2026
