# DaveMap IL2CPP · 潜水员戴夫地图与变速

在水下用右上角小地图跟踪位置，按 **M** 展开当前区域，指向漩涡入口查看目的地。默认使用中文图例。变速功能可单独关闭。

**[下载 Windows x64 安装器](https://github.com/qqzxc276869-bot/DaveMap-IL2CPP/releases/download/v1.4.3.1/DaveMap-Setup-1.4.3.1-win-x64.exe)**　·　[所有版本与校验文件](https://github.com/qqzxc276869-bot/DaveMap-IL2CPP/releases)

> 适用于《潜水员戴夫》Windows x64 **v1.0.6.2132.steam**，Unity 6000.0.52f1，IL2CPP。安装器会核对游戏元数据。**不适用于 Mono 版**，包括 v1.0.6.2144。其他版本尚未验证。

![安装器界面](docs/setup.png)

## 安装

1. 退出游戏，在 [Releases](https://github.com/qqzxc276869-bot/DaveMap-IL2CPP/releases) 下载 `DaveMap-Setup-1.4.3.1-win-x64.exe`。安装器使用 Windows 自带的 .NET Framework，未做代码签名。可将 `Get-FileHash` 的结果与同版 `SHA256SUMS.txt` 比对。
2. 双击安装器，点击「选择游戏」，找到 `DaveTheDiver.exe`。Steam 用户可从游戏的「管理 → 浏览本地文件」找到它。
3. 点击「安装地图插件」。如果已安装可识别的早期 IL2CPP 适配版，可以选择「备份并更新插件」。安装器在更新前会保存一份 `.dll.previous` 备份。
4. 使用平时的方式启动游戏。首次启动 BepInEx 可能联网获取 Unity 基础库并生成接口文件，耗时可能达数分钟。进入可自由游动的水下区域后查看小地图。主菜单、部分剧情及鲛人村不显示本插件的地图。

### 加载器和网络

安装器会复用匹配的 **BepInEx 6 IL2CPP win-x64 #793**。如果游戏目录中没有加载器，它会从 `builds.bepinex.dev` 下载约 33 MB 的前置压缩包，验证 SHA-256 后再解压。如果检测到冲突的加载器或被修改的插件，会保留原文件并提示。

也可以在 [BepInEx 官方下载页](https://builds.bepinex.dev/projects/bepinex_be) 找到第 793 版，下载下方文件，保留文件名并放在安装器旁边。这样安装时无需再次下载前置包。首次启动游戏仍可能需要联网。

```text
BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip
SHA-256  5B63D7D0E92A2448CCD13B738FF95FF1CC1026C6D718555D4DF8E6C824953AC4
```

## 快捷键与标记

| 操作 | 功能 |
| --- | --- |
| M / Esc | M 展开或收起地图，Esc 收起大地图 |
| 鼠标滚轮 / 中键拖动 | 指向大地图缩放，按住中键平移 |
| 指向区域入口 | 显示可识别的目的地 |
| F6 | 在常速与选定倍率之间切换，首次默认 2 倍 |
| F7 / F8 | 降低或提高倍率，支持 0.5、1、1.5、2、3 倍 |

下图为标记与边框的设计预览。从左到右依次为玩家、逃生点、区域入口、捕虫网、宝箱、武器、氧气和调料。

![不同尺寸和背景下的地图图标与边框](docs/icons.png)

## 设置与卸载

- 设置文件位于游戏目录下的 `BepInEx\config\com.davediver.maponly.cfg`，首次运行后生成。请在退出游戏后编辑。
- 仅使用地图时，把 `[SpeedControl]` 下的 `Enabled` 改为 `false`。要调整小地图，修改 `[DiveMap]` 下的 `MapSize`、`MapOpacity` 和 `MiniMapPosition`。
- 卸载时退出游戏，重新运行安装器，选择同一游戏后点击「卸载插件」。操作只移除识别到的插件和匹配的许可说明。BepInEx、设置文件、旧版备份和其他插件会保留。
- 安装后没有地图时，查看 `BepInEx\LogOutput.log` 是否出现 `DiveMap initialized`。请勿同时运行多个地图插件。反馈问题时提供游戏版本和相关报错，隐去个人路径与账号信息。

## 构建与验证

构建环境为 Windows x64、.NET SDK 10、.NET Framework 4.8。请使用已通过上述 BepInEx 版本启动过一次的游戏目录，确保存在 `BepInEx\interop`。构建脚本只读取本机引用，文件输出到 `build`。

```powershell
.\tools\Build-Plugin.ps1 -GamePath 'E:\Games\Dave the Diver'
.\tools\Build-Setup.ps1
```

用 Windows PowerShell 5.1 在临时目录中测试安装与卸载。测试使用本机游戏文件的副本和已下载的官方压缩包，不启动游戏。完成后临时目录会保留供检查，请勿上传其中的游戏文件。

```powershell
.\tools\Test-Setup.ps1 -SetupExe '.\build\DaveMap-Setup-1.4.3.1-win-x64.exe' -GamePath 'E:\Games\Dave the Diver' -LoaderZip '.\BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip' -Scratch $env:TEMP
```

公开版通过了安装、升级备份、重复安装、冲突保护和卸载测试。地图逻辑在同版本游戏副本中做过界面组件测试。公开版换用了原创图标和边框，尚未在实际潜水关卡逐项验证。

## 来源

基于其乐社区的 DaveMapSetup 1.4.3 地图插件及 DaveDiverExpansion 系列项目移植。详见 [来源说明](NOTICE.md) 和 [MIT 许可](LICENSE)。本项目为非官方社区 MOD。
