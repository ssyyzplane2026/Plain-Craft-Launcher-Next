<p align="center">
  <img src="docs/icon.png" width="128" alt="Next Craft Launcher" />
</p>

<h1 align="center">Next Craft Launcher</h1>

<p align="center">
  <b>基于 PCL 的第三方二次创作启动器 · 原汁原味下载 · 全地区联机 · 一键开服</b>
</p>

<p align="center">
  <a href="LICENSE">Apache-2.0（新增代码）</a> ·
  <a href="LICENCE">PCL 存储库合理使用指南（上游代码）</a> ·
  <a href="NOTICE">许可分层与署名</a><br/>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D6" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET-Framework%204.8-68217A" alt=".NET Framework 4.8" />
  <img src="https://img.shields.io/badge/language-VB.NET%20%2F%20WPF-512BD4" alt="VB.NET / WPF" />
</p>

> ⚠️ **非官方声明**
> 本项目是**第三方基于 [Plain Craft Launcher (PCL)](https://github.com/Meloong-Git/PCL) 独立进行二次创作的产物**，
> 并非 PCL 官方版本，与龙腾猫跃及 PCL 官方无任何关联。
> 原作者：**龙腾猫跃** · [赞助 PCL](https://meloong.com/afd/a/LTCat) · 二次开发：**ssyyzplane2026**

---

## 简介

Next Craft Launcher（NCL）在 PCL 原生 UI 与启动逻辑之上，补齐了三件事：

1. **原汁原味的游戏下载**：参照 PCL CE 的分类与多源下载实现，全地区可用、**不引入任何锁区限制**；
2. **全地区可用的联机**：PCL CE 风格开房 / 加入（EasyTier + 房间码）、Terracotta 联机、自定义公共节点；
3. **一键开服**：自动创建并下载服务端、配置 Java / 内存 / 端口、启动并广播到局域网。

同时提供环境自动安装（能装在 D 盘的都装在 D 盘），并保留 PCL 的蓝色主题、正版购买劝导、
赞助劝导与关于页署名。启动器标识、左上角文字与开屏图标均已改为 **NCL**。

---

## 功能特性

### 下载
- 照搬 PCL CE 的下载分类结构：**Minecraft / OptiFine / Forge / NeoForge / Cleanroom /
  Fabric / Legacy Fabric / LabyMod / LiteLoader / 世界 / 收藏夹** 等，安装包与社区资源条目齐全。
- 多源并行回退：官方源、BMCLAPI、MirrorZ、MCIM、8mi，以及 Forge/NeoForge Maven、
  Fabric Meta、OptiFine BMCLAPI、Cleanroom Releases、LabyMod manifest、
  CurseForge（`classId=6` 地图）等专用源。
- 全地区可用，**未移植 PCL CE 的 RegionPolicy / 锁区逻辑**。
- 支持打开来源页、加入 / 取消收藏（本地持久化），下载文件落到工作区 `Downloads`。

### 联机
- **PCL CE 风格全地区联机**：开房 / 加入、房间码 `U/XXXX-XXXX-XXXX-XXXX`、
  EasyTier 2.6.4、公共节点（默认 `wss://center.node.1tmc.top`）。
- **Terracotta 联机**：保留原有开房 / 加入与 LAN 广播（`224.0.2.60:4445`）。
- 设置页新增「**联机**」选项卡：玩家名、默认联机方案、局域网端口、优先直连 / 低延迟、
  自定义公共节点、一键开服默认值（内存 / 端口 / Java）、运行环境检测与自动修复、
  测试下载源、前往联机主页等。

### 一键开服
- 创建服务端实例、按版本与类型自动下载服务端 jar、配置 Java 路径 / 内存 / 端口 /
  正版验证、启动与停止、控制台输出、Minecraft LAN 广播。

### 环境与界面
- `Install-Environment.ps1` 自动安装：.NET SDK 8、net48 引用程序集、Temurin JRE 21、
  Terracotta、EasyTier 2.6.4、`Packet.dll`；全部落在工作区 `tools/`（默认 D 盘）。
- 保留 PCL 蓝色主题与原生控件（MyCard / MyButton / MyListItem 等）。
- 关于页：首位保留「龙腾猫跃」署名与赞助链接，新增
  `ssyyzplane2026 — Next Craft Launcher 的二次开发者！` 及头像。

---

## 获取发布版（推荐）

**最新版本：[1.0.0](https://github.com/ssyyzplane2026/Next-Craft-Launcher/releases/tag/v1.0.0)**（2026-12-05）

| 文件 | 说明 |
| --- | --- |
| `NextCraftLauncher-1.0.0.exe` | **单文件绿色版**，所有托管 DLL、皮肤模板、帮助文档与 native 依赖均已嵌入，双击即用，无需附带任何其他文件 |
| `CHANGELOG.md` | 1.0.0 完整更新日志 |

下载后建议校验 SHA-256：

```powershell
Get-FileHash "NextCraftLauncher-1.0.0.exe" -Algorithm SHA256
# 78487940E04685AEC65671EA4BCAEED2A59786547A8525C4FFBA343AD6C1BAD1
```

> 运行环境：Windows 10/11 + .NET Framework 4.8（系统通常已自带）。
> 运行时会在 exe 同级目录自动创建 `PCL\` 文件夹存放日志、设置与释放的 native DLL，属正常行为。
> 首次启动会弹出 PCL 上游「开源版本说明」提示，可关闭。

---

## 快速开始（从源码构建）

> 环境要求：Windows 10/11 x64、PowerShell 5.1+、.NET Framework 4.8 运行时。
> 构建工具与运行时由脚本自动下载，无需手动安装 Visual Studio。

### 1. 克隆

```bash
git clone https://github.com/ssyyzplane2026/Next-Craft-Launcher.git
cd Next-Craft-Launcher
```

### 2. 安装环境并构建（首次）

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Install-Environment.ps1 -Build
```

`-Build` 会调用 `tools\dotnet\dotnet.exe` 编译 `Plain Craft Launcher 2 SDK.vbproj`，
产物为 `Plain Craft Launcher 2\bin\Release\Next Craft Launcher.exe`。
可用 `-SkipJava` / `-SkipTerracotta` 跳过对应步骤。

> `tools/` 位于**仓库的上一级目录**（`$PSScriptRoot` 的父目录），
> 因此多个工作区可以共用同一套运行时，且不会进入 git 仓库。

### 3. 启动

```cmd
Run-Launcher.cmd
```

该脚本会复查环境，然后启动 `Next Craft Launcher.exe`。
若只想手动构建，也可直接执行：

```cmd
tools\dotnet\dotnet.exe build "Plain Craft Launcher 2\Plain Craft Launcher 2 SDK.vbproj" -c Release ^
  -p:FrameworkPathOverride=tools\nuget\microsoft.netframework.referenceassemblies.net48\1.0.3\build\.NETFramework\v4.8
```

> 注意：仓库内同时保留上游旧式 `Plain Craft Launcher 2.vbproj` 与 SDK 风格的
> `Plain Craft Launcher 2 SDK.vbproj`。**实际构建请用后者**——它采用显式
> Compile/Page 清单，避免 SDK 通配误编译 PCL 已废弃的源码
> （如 `Controls\MySliderDot.xaml.vb`）。

---

## 使用指引

| 目标 | 操作 |
| --- | --- |
| 全地区开房 / 加入 | 「联机」页 → PCL CE 开房 / 加入，复制或输入房间码 |
| Terracotta 联机 | 「联机」页 → Terracotta 开房 / 加入 |
| 调整联机参数 | 设置 → 联机（玩家名、端口、节点、直连偏好等） |
| 一键开服 | 「联机」页 → 一键开服，填写名称 / 版本 / 类型 / 内存 / 端口后启动 |
| 下载游戏与资源 | 「下载」页 → 选择分类 → 下载 / 打开来源页 / 加入收藏夹 |
| 检查运行环境 | 设置 → 联机 → 运行环境 → 检测 / 自动安装修复 |

---

## 目录结构

```
Next-Craft-Launcher/
├── Plain Craft Launcher 2/              主程序（WPF / VB.NET，net48）
│   ├── Modules/Minecraft/
│   │   ├── ModLinkServer.vb             一键开服 / Terracotta / LAN 广播
│   │   ├── ModCEFeatures.vb             多源下载 / EasyTier / 房间码
│   │   └── ModCEDownload.vb             PCL CE 下载分类
│   ├── Pages/PageDownload/              下载页（含 PageDownloadCE）
│   ├── Pages/PageLink/                  联机主页、一键开服页
│   ├── Pages/PageSetup/                 设置（含 PageSetupLink 联机选项卡）
│   ├── Images/icon.ico                  开屏 / 程序图标（NCL）
│   └── Plain Craft Launcher 2 SDK.vbproj   实际构建工程
├── MeloongCore/                         上游基础库（Apache-2.0，vendored 源码）
├── PCLCS/                               上游 C# 辅助项目
├── patches/                             上游历史版本补丁
├── docs/icon.png                        图标预览
├── Install-Environment.ps1              环境自动安装（可加 -Build）
├── Run-Launcher.cmd                     一键启动
├── LICENSE                              Apache-2.0 全文（本项目新增代码）
├── LICENCE                              《PCL 分发有限许可》+《PCL 存储库合理使用指南》原文
├── NOTICE                               许可分层、署名、第三方致谢
└── README.md
```

---

## 许可证（重要）

本仓库**不是单一 Apache-2.0 项目**，采用分层许可，详见 [NOTICE](NOTICE)：

| 范围 | 许可 |
| --- | --- |
| 本项目原创 / 新增代码、文档、脚本、图标重绘 | [Apache License 2.0](LICENSE) · © 2026 ssyyzplane2026 |
| 源自上游 PCL 的代码 | [《PCL 分发有限许可》+《PCL 存储库合理使用指南》](LICENCE)（**不适用 Apache-2.0**） |
| MeloongCore | Apache License 2.0（见 `MeloongCore/LICENSE.txt`） |
| JRE / Terracotta / EasyTier 等运行时 | 不包含在本仓库，按各自原许可分发 |

本项目属于指南定义的「**重度使用**」，已履行署名、关于页首位署名与赞助链接、
公开源代码、保留 LICENCE 指南文件、保留蓝色主题与正版 / 赞助劝导等义务。

> ⚠️ **名称条款提示**：《PCL 存储库合理使用指南》重度使用条款第 2 条要求衍生作品名称
> 以「Plain Craft Launcher (PCL)」开头并添加第三方后缀。本项目沿用使用者指定的
> 名称「Next Craft Launcher」，与该条文字要求存在差异。若需完全合规，建议更名为
> 「Plain Craft Launcher (PCL) - Next Craft」或向
> [PCL 作者申请名称例外](https://github.com/Meloong-Git/PCL/discussions)。
> 在更名前，本项目不主张已满足该条，其余条款均照常履行。

---

## 致谢

- **龙腾猫跃** — Plain Craft Launcher 原作者 · [赞助 PCL](https://meloong.com/afd/a/LTCat)
- [PCL-Community/PCL-CE](https://github.com/PCL-Community/PCL-CE) — 下载与联机功能参考
- [Axolotl-Launcher/Axolotl](https://github.com/Axolotl-Launcher/Axolotl) — Terracotta / 一键开服参考
- [EasyTier](https://github.com/EasyTier/EasyTier) — 全地区联机组网
- BMCLAPI、MCIM、MirrorZ、8mi、Forge、NeoForge、Fabric、Legacy Fabric、
  Cleanroom、LabyMod、OptiFine、CurseForge 等项目及维护者
- 关于页保留的 PCL 原致谢名单（bangbang93、z0z0r4、重庆大学开源镜像站、
  00ll00、Patrick、Hao_Tian、MCBBS、PCL 内群等）

二次开发：**ssyyzplane2026**

---

## 免责声明

本软件按「现状」提供，不提供任何明示或暗示的担保。使用者需自行遵守
Minecraft 最终用户许可协议（EULA）及所在地区法律法规；使用第三方镜像源、
公共联机节点与联机工具的风险由使用者自行承担。

本项目与 Mojang / Microsoft、PCL 官方及上述第三方项目均无隶属或背书关系。
