# ADR 0007 工作台业务部件扩展

## 状态

已实施

## 背景

工作台部件由后端 `WidgetManager` 扫描，旧实现可以通过 `Permission` 和 `AdminOnly` 做代码级过滤，但 `/Cube/Widget` 不能配置角色可见性。Vue 工作台也只能对少数系统部件做专用渲染，业务部件没有统一的组件注册入口。

## 决策

1. 业务项目直接实现 `IWidget` 并标注 `[Widget]`，已被项目引用的 DLL 中的实现也参与扫描。
2. `WidgetAttribute.Permission` 保留为代码默认策略。
3. 运行时角色策略保存到 `Parameter` 的 `Widget.Permission` 分类，缺少覆盖策略时回退到代码默认策略。
4. `Dashboard` 在后端完成最终可见性过滤，Vue 不承担权限判断。
5. Vue 增加 `registerWorkbenchWidget` 注册表，业务应用可以按部件名注册自定义卡片组件。
6. 未注册 Vue 组件的业务 `Content` / `Kv` 部件继续使用通用键值渲染。
7. Vue 不执行服务端 HTML，复杂交互使用注册组件完成。

## 权限优先级

```text
全局启用 → AdminOnly → Widget.Permission → WidgetAttribute.Permission → 用户布局隐藏
```

## 结果

- 业务部件无需单独登记即可出现在工作台管理页和 Dashboard 数据中。
- 系统管理员可以在 `/Cube/Widget` 配置继承、所有角色、指定角色和全部隐藏。
- 角色没有权限时，后端响应不包含部件。
- 业务前端可以渐进地从通用键值卡升级到自定义 Vue 卡片。
