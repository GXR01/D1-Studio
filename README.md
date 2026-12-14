# D1 Studio

面向 Windows 和团结引擎 1.6.14 的个人开发模板。用桌面启动器创建项目，在引擎右侧的 D1 Codex 对话面板里开发和调试。

[下载 Windows 版](https://github.com/GXR01/D1-Studio/releases/latest) · [使用手册](Docs/Development.md) · [连接排查](Docs/MCP.md) · [开发规范](AGENTS.md)

![D1 Studio 项目库](Docs/Studio.png)

## 第一次使用

1. 准备 Windows、.NET Framework 4.8、团结引擎 1.6.14、Git for Windows、Python 3.12、[uv / uvx](https://docs.astral.sh/uv/) 和 [Codex CLI](https://developers.openai.com/codex/cli/)。在终端执行 `codex login`。支持能从 PATH 找到的 codex.exe 和 Windows x64 的 npm 安装。
2. 下载并完整解压 **D1-Studio-v1.0.0-Windows.zip**，或者直接克隆本仓库。请将启动器和母工程放在一起。附带的本地可执行文件未签名，可按下文自行编译。
3. 运行 **D1 Studio.exe**，从设置中选择 Tuanjie.exe。点击 **模板中心**，选择 2D 或 3D，将新项目放在母工程以外的文件夹。也可以直接用团结引擎打开母工程。
4. 第一次需要访问 GitHub、团结包注册表和 Python 包源。依赖导入完成后，右侧面板会连接本机 Codex 和 Unity MCP。可通过 **Window → D1 Codex** 手动唤回，或将标签拖到右侧。
5. 播放后拖动屏幕左下角的摇杆。收集 8 枚晶体后自动重置，可以用鼠标模拟触控。封面是项目主题插画，示例的几何场景由脚本在运行时生成。

![模板中心](Docs/Templates.png)

## 与编辑器对话

选择 Hierarchy 中的对象，点击面板的“选中”，再输入“检查这个对象的输入和碰撞设置”。用 **Ctrl + Enter** 发送，Enter 换行。可拖入资源和图片，通过加号菜单附加截图或剪贴板图片。

面板会将当前工程根目录作为工作目录，按目录查询本机可读取的会话。支持流式回复、历史、模型与推理强度、工具活动、审批、停止和 Diff。后台进程在普通脚本重编译期间保留未确认事件。规划选项使用只读代码会话和规划提示。

每个工程使用独立的本机会话进程，共用回环地址 `http://127.0.0.1:8080/mcp` 上的 MCP 服务。执行对话前绑定当前工程的实例。关闭桌面启动器不会关闭编辑器插件。只在可信工程中运行，确认发给模型的附件和权限。

## 安装到现有团结工程

先备份工程。将 [模板清单](Packages/manifest.json) 中的 com.coplaydev.unity-mcp 和 com.unity.nuget.newtonsoft-json 依赖合并到已有清单。将 **D1-Codex-v1.0.0.zip** 解压到 Packages 目录，使 com.d1.codex/package.json 位于其中。重启编辑器，确保 8080 端口可用。该插件仅用于编辑器，Windows 以外平台未验证。

## 开发与验证

- [工程结构](Docs/Architecture.md) · [插件版本](Docs/Plugins.md) · [代码风格](Docs/CodingStandards.md)
- [Codex App Server](https://developers.openai.com/codex/app-server/) 使用本机 CLI 的 stdio 协议。验证使用 0.177.4，其他版本的协议可能不同。
- 母工程内运行下方命令重建启动器和后台进程。Tools/Artwork.cs 是封面和图标的绘制源码。
- Test Runner 可运行 EditMode 和 PlayMode。后者需要将示例设为第一个启用场景。可选的 `node Tools/Probe.cjs` 在 Windows 验证主机、账户状态、模型列表、重连和工程目录。
- 本项目独立开发，与 OpenAI、Unity、团结引擎无官方隶属关系。外部依赖按各自许可证使用。

```powershell
powershell.exe -NoProfile -File .\Tools\Build.ps1 -Editor "D:\unity\Editor\Tuanjie.exe"
```
