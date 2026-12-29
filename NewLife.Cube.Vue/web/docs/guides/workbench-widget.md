# 工作台业务部件

本文说明业务项目如何使用 `cube-vue` 注册和渲染工作台部件。

## 1. 数据来源

工作台首页 `core/pages/PageHome.vue` 请求后端：

```text
GET /api/Admin/Index/Dashboard
```

后端已经完成部件扫描、启停、角色过滤和用户布局过滤。前端只渲染响应中的部件，不自行判断角色权限。

## 2. 直接注册后端部件

在业务项目中实现 `IWidget` 并添加 `[Widget]` 特性即可。

```csharp
[Widget("BizOrderSummary", "订单概览", Category = "Order", WidgetType = WidgetTypes.Content)]
public sealed class OrderSummaryWidget : IWidget
{
    public Object GetData() => new { Today = 12, Pending = 3 };
}
```

业务项目直接实现即可。已被项目引用的 DLL 中的 `IWidget` 实现也支持自动扫描。

## 3. 注册 Vue 卡片组件

默认情况下，未知业务部件使用通用键值卡。需要复杂交互或自定义视觉时，在业务应用入口注册渲染器。

通用键值卡会为框架协议字段提供多语言标题。当前内置字段包括 `message`、`checkedAt` 和 `source`，分别对应说明、检查时间和来源。业务部件返回的其他字段保留原始键名，业务语义较复杂时应注册 Vue 渲染组件并自行提供字段标题。

```ts
import { registerWorkbenchWidget } from '@newlifex/cube-vue/core/pages/workbench/widgetRegistry';
import OrderSummaryCard from './widgets/OrderSummaryCard.vue';

registerWorkbenchWidget('BizOrderSummary', OrderSummaryCard);

export { default as routes } from './routes';
```

组件会收到 `widget` 和 `data` 两个属性。注册键必须与后端 `WidgetAttribute.Name` 相同。重复注册会保留首次注册结果并输出告警，系统内置部件不能被业务渲染器覆盖。

## 4. 当前渲染规则

```text
业务注册组件
    ↓
系统内置专用渲染
    ↓
通用键值渲染
    ↓
空状态
```

KPI 部件不需要注册 Vue 组件。只要返回 `Value`、`Trend`、`Url`，即可使用现有 KPI 渲染。

服务端 HTML 不会由 Vue 直接执行。需要富交互内容时使用注册组件。

## 5. 角色配置

代码默认策略可以使用：

```csharp
[Widget("BizOrderSummary", "订单概览", Permission = "销售经理,运营主管")]
```

系统管理员也可以在 `/Cube/Widget` 配置继承、所有角色、指定角色或全部隐藏。角色过滤在 `Dashboard` 后端完成。

## 6. 验收

- 目标角色的 `Dashboard` 响应包含业务部件。
- 非目标角色的 `Dashboard` 响应不包含业务部件。
- 未注册 Vue 组件时，业务部件仍能显示通用键值卡。
- 注册 Vue 组件后，组件能收到正确的 `widget` 和 `data`。
- 全局禁用、用户隐藏、排序和重置行为保持有效。
