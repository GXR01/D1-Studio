# 开发规范
- C# 类型、方法与公开属性使用 PascalCase，局部变量与私有字段用 camelCase。Inspector 参数首选私有字段配 SerializeField。
- 在 OnDisable 对称取消事件订阅。异步流程传递取消令牌，防止销毁后回写。关闭场景时取消补间、释放临时纹理和运行时材质。
- 避免在 Update 中查找组件或创建集合。物理操作在 FixedUpdate。控件使用 Input System 的指针事件并考虑指针取消、多点触控及安全区。
- 测试至少包含正常流程、边界输入和生命周期切换。注释解释中文业务意图，避免重复代码。
