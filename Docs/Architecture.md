# 工程架构
- Game.Core 存放可独立测试的逻辑。Game.Runtime 放在 Scripts 中，引用 Core。Editor 下的 Game.Editor 仅进入编辑器。
- Art 包含 Sprites、Models、Materials、Textures、Animations 与 VFX。Audio 划分 BGM 和 SFX。场景、预制件、字体与配置放在 Scenes、Prefabs、Fonts 与 Settings。
- 示例集中于 _Examples，依赖运行时代码。OrbitRun 在开始播放后构建场景元素与 UI。空白场景保留主相机，3D 额外包含光源。
- D1 Codex 是独立嵌入式包。UI Toolkit 与命名管道客户端在 Editor 中，Tools~ 下的后台进程只在 Windows 编辑器使用。D1 Studio 是独立启动器，游戏运行时不依赖它。
- 母工程的 Tools/Build.ps1 使用引擎自带 Roslyn 和 .NET Framework 4.8 重建两个程序。Docs/Pinned.json 是模板锁定清单，升级依赖时需要同步。
