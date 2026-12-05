<p align="center">
  <img src="docs/icon.png" width="128" alt="Plain Craft Launcher Next" />
</p>

<h1 align="center">Plain Craft Launcher Next</h1>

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
  <img src="https://img.shields.io/badge/version-1.0.1-0078D6" alt="Version 1.0.1" />
</p>

> ⚠️ **非官方声明**
> 本项目是**第三方基于 [Plain Craft Launcher (PCL)](https://github.com/Meloong-Git/PCL) 独立进行二次创作的产物**，
> 并非 PCL 官方版本，与龙腾猫跃及 PCL 官方无任何关联。
> 原作者：**龙腾猫跃** · [赞助 PCL](https://meloong.com/afd/a/LTCat) · 二次开发：**ssyyzplane2026**

---

## 简介

**Plain Craft Launcher Next**（缩写 **PCLN**）以 PCL 原生 UI 与启动逻辑为基础，补齐了三件事：

1. **原汁原味且全地区可用的游戏下载**：参照 PCL CE 的分类与多源下载实现，**不引入任何锁区限制**；
2. **联机**：集成 PCL CE 的 EasyTier / Scaffolding 房间码方案与 Axolotl 的 Terracotta 联机；
3. **一键开服**：自动创建并下载服务端、配置 Java / 内存 / 端口、启动并广播到局域网。

此外还提供**环境依赖自动安装**（JRE 21、Terracotta、EasyTier、.NET SDK 等），能装在 D 盘的一律装到 D 盘。

### 名称与合规

项目遵循《**PCL 存储库合理使用指南**》的重度使用条款。该指南条款 2 要求衍生作品名称以「Plain Craft Launcher」开头并添加足以表明第三方修改的后缀，因此本版本定名为 **Plain Craft Launcher Next**——以 `Plain Craft Launcher` 开头、后缀 `Next` 标明第三方二次创作，窗口标题、程序集名、关于页与启动标识同步统一。

> 指南原文示例包含 `(PCL)` 缩写；若上游要求逐字匹配，可进一步使用 `Plain Craft Launcher (PCL) - Next`，或向 [PCL 作者申请名称例外](https://github.com/Meloong-Git/PCL/discussions)。
>
> GitHub 仓库已同步更名为 [`Plain-Craft-Launcher-Next`](https://github.com/ssyyzplane2026/Plain-Craft-Launcher-Next)，与软件名称保持一致；旧地址 `Next-Craft-Launcher` 由 GitHub 自动重定向。

除名称外，其余条款同样照常履行：第三方二次创作声明、关于页首位保留龙腾猫跃署名与赞助链接、公开源码、保留根目录 `LICENCE` 指南文件、保留 PCL 蓝色主题与正版 / 赞助劝导。详见 [NOTICE](NOTICE)。

---

## 功能

### 游戏下载（全地区可用）

- 分类结构照搬 PCL CE：**Minecraft / OptiFine / Forge / NeoForge / Cleanroom / Fabric / Legacy Fabric / LabyMod / LiteLoader** 共 9 类安装包，社区资源含**模组、整合包、材质包、资源包、光影、世界（地图）、收藏夹**。
- 游戏本体按正式版 / 快照版 / 远古版分组并显示版本数量。
- 多源自动回退：Mojang 官方源、BMCLAPI、MirrorZ、MCIM、8mi，以及 Fabric / Legacy Fabric Meta、Forge / NeoForge Maven、Cleanroom GitHub Releases、LabyMod manifest、CurseForge 地图镜像等。
- 支持下载、打开来源页、加入 / 取消收藏（本地持久化），下载文件落到工作区 `Downloads`。

### 联机

- **PCL CE 风格全地区联机**：EasyTier 2.6.4 + 公共节点、Scaffolding 房间码（`U/XXXX-XXXX-XXXX-XXXX`）、「优先直连 / 低延迟」连接策略。
- **Terracotta 联机**：开房 / 加入房间，Minecraft LAN 广播（`224.0.2.60:4445`）。
- **设置 → 联机** 选项卡：联机身份、连接选项、公共节点、一键开服默认值、运行环境检测与修复、测试下载源、打开工具目录、快捷开房。

### 一键开服

- 创建服务端实例、按版本与类型自动下载服务端 jar、配置 Java 路径 / 内存 / 端口 / 正版验证、启动与停止、控制台输出。
- 支持 Vanilla / Forge / NeoForge / Fabric 等类型。

### 自动环境与依赖安装

- `Install-Environment.ps1`：JRE 21、Terracotta、EasyTier、`Packet.dll`、.NET SDK 8 与 net48 引用程序集，优先安装到 D 盘 `tools/`。
- `Run-Launcher.cmd`：复查环境并一键启动。

### 账户与验证（1.0.1 新增）

- **微软正版验证**：内置微软官方公开的 Minecraft 客户端 ID（`00000000402b5328`），走 Live 授权码流，**无需自行注册 Azure 应用、无需 Mojang AppID 审核、无需填写任何 API**。登录时自动打开微软官方网页，把跳转后地址栏的完整链接（含 `code=`）粘贴回启动器登录窗口即可完成验证。
- **CurseForge 完整功能**：模组、整合包、材质包、光影与世界（地图）的搜索、详情与文件下载默认走 MCIM 镜像（`mod.mcimirror.top/curseforge`，100% 兼容官方 API 结构、鉴权由镜像代付），**无需申请 API Key**；下载源默认优先镜像，避免官方源 403。
- **第三方验证登录（Authlib-Injector / 外置登录）**：在 **设置 → 联机与账户 → 第三方验证登录** 中填写 Yggdrasil 认证服务器（默认预置 LittleSkin）、显示名称与注册页，点击「启用并切换」即可在启动页用皮肤站账号（邮箱/用户名 + 密码）登录；支持测试连接、LittleSkin 一键预设与恢复正版 / 离线。启用后切换游戏版本依然生效。
- **高级选项**：设置环境变量 `PCL_MS_CLIENT_ID` 可改用自建 Azure 应用（自动切回设备码流），`PCL_CURSEFORGE_API_KEY` 可切换 CurseForge 官方 API 直连。

### 界面与品牌

- 保留 PCL 原版界面、蓝色主题、正版购买与赞助劝导。
- 窗口标题、程序集名、左上角标识与开屏 / exe 图标统一为 **PCLN**。
- 关于页保留 PCL 原作者与协力开发者署名、赞助按钮，并加入 `ssyyzplane2026` 二次开发者署名与头像。

---

## 获取发布版（推荐）

**最新版本：[1.0.1](https://github.com/ssyyzplane2026/Plain-Craft-Launcher-Next/releases/tag/v1.0.1)**（2026-12-05）

| 文件 | 说明 |
| --- | --- |
| `PlainCraftLauncherNext-1.0.1.exe` | **单文件绿色版**，所有依赖已嵌入，双击即用，无需附带任何 DLL 或资源文件 |
| `CHANGELOG.md` | 完整更新日志（含 1.0.0 与 1.0.1） |

> GitHub 不支持 release 附件名含空格，故下载文件名为 `PlainCraftLauncherNext-1.0.1.exe`（列表显示名为 `Plain Craft Launcher Next.exe`）。下载后可按需重命名，不影响运行。

SHA-256 校验：

```powershell
Get-FileHash "PlainCraftLauncherNext-1.0.1.exe" -Algorithm SHA256
# FC4C18A80120797991498F016687735445B69F30BBB05D8D60FBBA63E1F8DD31
```

**单文件说明**：exe 已通过 PCL 内置的动态程序集加载机制嵌入全部托管 DLL（Newtonsoft.Json、NAudio、MeloongCore、PCLCS 等）、皮肤模板、帮助文档、Forge 安装器 jar 与 native `libwebp.dll`，运行时按需释放；`bin\Release` 中的 `Resources\*.dll` 只是开发副本，运行时**不需要**。

> 运行环境：Windows 10/11 + **.NET Framework 4.8**（系统通常已自带）。
> 运行时会在 exe 同级目录自动创建 `PCL\` 文件夹存放日志、设置与释放的 native DLL，属正常行为。
> 1.0.1 起已内置官方服务凭据，不再弹出要求自行申请密钥的「开源版本说明」。

---

## 从源码构建

> 环境要求：Windows 10/11 x64、PowerShell 5.1+、.NET Framework 4.8 运行时。
> 构建工具与运行时由脚本自动下载，无需手动安装 Visual Studio。

### 1. 克隆

```bash
git clone https://github.com/ssyyzplane2026/Plain-Craft-Launcher-Next.git
cd Plain-Craft-Launcher-Next
```

### 2. 安装环境并构建（首次）

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Install-Environment.ps1 -Build
```

`-Build` 会调用 `tools\dotnet\dotnet.exe` 编译 `Plain Craft Launcher 2 SDK.vbproj`，
产物为 `Plain Craft Launcher 2\bin\Release\Plain Craft Launcher Next.exe`。
可用 `-SkipJava` / `-SkipTerracotta` 跳过对应步骤。

> `tools/` 位于**仓库的上一级目录**（`$PSScriptRoot` 的父目录），
> 因此多个工作区可以共用同一套运行时，且不会进入 git 仓库。

### 3. 启动

```cmd
Run-Launcher.cmd
```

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
Plain-Craft-Launcher-Next/
├── Plain Craft Launcher 2/              主程序（WPF / VB.NET，net48）
│   ├── Modules/Minecraft/
│   │   ├── ModLinkServer.vb             一键开服 / Terracotta / LAN 广播
│   │   ├── ModCEFeatures.vb             多源下载 / EasyTier / 房间码
│   │   └── ModCEDownload.vb             PCL CE 下载分类
│   ├── Pages/PageDownload/              下载页（含 PageDownloadCE）
│   ├── Pages/PageLink/                  联机主页、一键开服页
│   ├── Pages/PageSetup/                 设置（含 PageSetupLink 联机选项卡）
│   ├── Images/icon.ico                  开屏 / 程序图标（PCLN）
│   └── Plain Craft Launcher 2 SDK.vbproj   实际构建工程
├── MeloongCore/                         上游基础库（Apache-2.0，vendored 源码）
├── PCLCS/                               上游 C# 辅助项目
├── patches/                             上游历史版本补丁
├── docs/icon.png                        图标预览
├── Install-Environment.ps1              环境自动安装（可加 -Build）
├── Run-Launcher.cmd                     一键启动
├── CHANGELOG.md                         更新日志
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

请**勿**将上游 PCL 代码视为 Apache-2.0 授权；`LICENCE` 原文请勿删除或修改。

---

## 致谢

- [Meloong-Git/PCL](https://github.com/Meloong-Git/PCL) — 龙腾猫跃，界面、内核与启动逻辑基础
- [PCL-Community/PCL-CE](https://github.com/PCL-Community/PCL-CE) — 下载分类、多源下载与 EasyTier 联机设计参考
- [Axolotl-Launcher/Axolotl](https://github.com/Axolotl-Launcher/Axolotl) — Terracotta 联机与一键开服设计参考
- BMCLAPI、MCIM、MirrorZ、8mi 等镜像源，以及 Forge、NeoForge、Fabric、Legacy Fabric、Cleanroom、LabyMod、OptiFine、CurseForge、Mojang 等项目与维护者
- 关于页保留的 PCL 原致谢名单与赞助链接

二次开发：**ssyyzplane2026**

---

## 免责声明

本软件按「现状」提供，不提供任何明示或暗示的担保。使用者需自行遵守 Minecraft 最终用户许可协议（EULA）及所在地区法律法规；使用第三方镜像源、公共联机节点与联机工具所产生的风险由使用者自行承担。

本项目与 Mojang / Microsoft、PCL 官方及上述第三方项目之间，均不存在隶属、授权背书或官方合作关系。
