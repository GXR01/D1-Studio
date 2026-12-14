# 插件与版本
- MCP for Unity 10.3.0 与 mcpforunityserver 10.3.0 配对使用。编辑器包锁定到 81542a7e86。
- Input System 1.14.0 与 Cinemachine 2.10.3 分别用于触控及虚拟相机。避免混用旧输入。
- UniTask 2.5.11 负责等待和取消。LitMotion 2.0.2 负责 UI 补间，依赖 Collections 1.5.1。
- UGUI、TextMeshPro、Newtonsoft JSON 和 Unity Test Framework 已在清单中。使用 TMP 的工程需导入所需字体资源。
- 插件管理页查看母工程缓存。恢复只改模板声明的直接依赖，重开引擎完成解析后检查锁文件和控制台。
- 第三方依赖由包管理器下载，使用各自的授权条款。仓库没有打包 Unity、Codex CLI 或第三方缓存。
