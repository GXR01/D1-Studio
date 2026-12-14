# D1 工程协作约定

## 每次任务
- 使用中文与用户沟通。先读当前目录的 ProjectSettings/ProjectVersion.txt、Packages/manifest.json 和相关程序集。以当前 Unity 工程根为工作目录，检查 git status 并保留用户未提交的更改。
- 引擎为团结 1.6.14，内置管线，移动端优先。业务放在 Assets/_Project。优先复用已有预制件和服务。示例是可选依赖，不能从正式代码引用它。
- 场景与 Prefab 优先使用 Unity MCP。先读取 mcpforunity://instances，根据工程根目录校验实例，使用 set_active_instance 选择目标，再读取 mcpforunity://editor/state、mcpforunity://project/info。无法确定时停止场景操作。
- 团结使用 .scene。新建、打开、保存用 d1_scene，传 action=create/open/save 和完整 Assets/...scene 路径。启用项目工具隔离时通过 execute_custom_tool 调用。切换前检查脏场景，禁止丢弃未保存工作。
- 优先使用 Undo 与 SerializedObject 编辑资产，移动资源保留 .meta，禁止直接改 Library 和第三方缓存。不要覆盖用户配置、打印令牌或上传个人数据。
- 改动 C# 后等待导入、编译和域重载结束，检查控制台，再绑定组件。按影响运行 EditMode、PlayMode 测试。涉及美术或 UI 时运行并截图检查横竖屏、安全区和点击区域。
- 完成时列出实际变化、验证结果和未测事项，区分编译通过与手动运行效果。合并或发布前检查差异和敏感信息。

## 代码与文档
阅读 Docs/Architecture.md、Docs/Development.md、Docs/Plugins.md 与 Docs/MCP.md。新增模块使用清晰命名，按职责划分程序集，避免引入额外框架。
