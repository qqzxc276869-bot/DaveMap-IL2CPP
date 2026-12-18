# 来源和许可

本项目将《潜水员戴夫》地图与变速 MOD 1.4.3 适配到 Windows x64 的 Unity IL2CPP 版本，另行实现安装器。项目与游戏开发商、发行商及下列组件作者没有隶属关系。

- 地图和变速代码以 [其乐社区用户 314386 发布的 DaveMapSetup 1.4.3](https://keylol.com/t1057646-1-1) 为基础。原包附有 Map-MIT.txt 和 Map-NOTICE.md。本仓库的 C# 源码由该包中采用 MIT 许可的地图插件还原并修改，未使用其安装程序代码。
- 原作者说明，地图渲染、标记及物件追踪基于 [yslailo / DaveDiverExpansion 2.0](https://github.com/yslailo/DaveDiverExpansion2.0/commit/863123acf46b6bba8feeffa3e4eff1bd6fa3289e)，其框架和原始功能来自 [WhiteMinds / dave-diver-expansion](https://github.com/WhiteMinds/dave-diver-expansion)。两者声明采用 MIT 许可。版权声明与许可全文见 LICENSE。
- 本版调整了插件入口、IL2CPP 类型注册、对象访问、输入及字体兼容性。程序内置的标记和边框由 tools/DrawHud.cs 绘制。游戏运行时可读取已安装游戏中的物品图标，相关权利归原权利人所有。
- 安装器在需要时获取 [BepInEx 6 IL2CPP x64 第 793 版](https://builds.bepinex.dev/projects/bepinex_be) 的独立官方发行包。BepInEx 及其依赖适用各自的许可，详见 [BepInEx 源码](https://github.com/BepInEx/BepInEx/tree/dbc82f05b8ea34833de5b6a723eb60dd8398e0b1)。本仓库及安装 EXE 均不附带这些二进制组件、Unity 库、游戏本体、游戏资源或存档。
