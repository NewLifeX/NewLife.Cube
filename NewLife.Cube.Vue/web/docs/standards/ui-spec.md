# UI 规范

> **状态：当前。** 这是前端 UI 的唯一权威规范；设计方法论与 Element Plus / Tailwind 分工见 [ADR 0003](../decisions/0003-element-plus-tailwind-design-system.md)。

## 系统边界

- Element Plus 负责组件外观、状态和可访问性基础能力。
- Tailwind 负责页面级 `flex`、`grid`、间距和响应式布局。
- `src/theme/tailwind.css` 将 Tailwind 语义类映射到 Element Plus `--el-*` 变量；主题切换时 UI 必须自动跟随。
- 框架已有业务组件优先于 Element Plus，Element Plus 优先于新建自定义组件。
- 组件定制（如 `CubeTable` 插槽）同样必须遵守上述令牌规则；详见 [CubeTable 引擎](../architecture/cube-engine.md) 与 [页面定制](../guides/customize-page.md)。

页面级布局禁止同时使用 Tailwind 栅格与 `el-row`/`el-col`；后者仅适用于 `el-form` 内的字段网格。理由见 [ADR 0003](../decisions/0003-element-plus-tailwind-design-system.md)。

## 页面类型

| 类型       | 目的                   | 结构                               |
| ---------- | ---------------------- | ---------------------------------- |
| 详情/设置  | 查看或编辑单个对象     | `max-w-[800px]`，卡片纵向堆叠      |
| 列表       | 管理一批对象           | `max-w-[1200px]`，筛选、表格、分页 |
| 仪表盘     | 概览与监控             | 统计卡片与图表/列表网格            |
| 全屏工作区 | 画布、编辑器等连续操作 | 不限宽，自由布局                   |

列表页先判断默认 `DefaultEntity` 与 Section 覆盖能否满足；能满足时不得重写整页。

## 颜色与主题

- 仅使用 `--el-*` 语义变量或其 Tailwind 语义映射；禁止硬编码主题颜色和 Tailwind 默认调色板（例如 `bg-red-500`）。
- `--el-color-primary` 表示主操作；`success`、`warning`、`danger`、`info` 只承载对应语义。
- 当前主题族在 `core/themes/`：六套气质 `qinglan`（默认）、`qingchuan`、`songmo`、`mushan`、`xuansu`、`chapo`，各含浅 / 深；切换逻辑在 `core/composables/useTheme.ts`，默认清岚浅色。
- 新主题只覆盖 Element Plus 语义变量，并在 `core/themes/index.ts` 与 `useTheme.ts` 注册；不要新增 `--app-*` 或其他平行色彩 token。
- 主题只换颜色、表面、边线、阴影、图表与插画色调，不改布局和尺寸；用户本机保存主题 / 明暗 / 密度，管理员站点设置负责全站表单打开方式（抽屉 / 弹窗）。
- 遮罩变量分工：`--el-mask-color` 用于 Element Plus 的加载遮罩等组件，浅色下保持浅色半透明、深色下用深色默认值；移动端侧栏与弹窗遮罩用 `--el-overlay-color-lighter`，不要把 `--el-mask-color` 覆写为黑色。

常用 Tailwind 映射：`bg-primary`、`bg-bg-page`、`bg-bg-overlay`、`bg-fill`、`text-text-primary`、`text-text-regular`、`text-text-secondary`、`border-border`。

## 间距、圆角与动效

- 使用 Tailwind 4px 间距阶梯：4/8/12/16/20/24/32。
- 圆角按层级取值：控件 8–10px，卡片 14–16px，弹窗 / 抽屉 20px；登录大卡片可到 26px，同屏不超过 4 档。
- `el-card` 使用 `shadow="never"`，用边框区分层级。
- hover 仅改变背景或边框；禁止 `translateY`、缩放和装饰性弹跳。

## 组件与交互

| 场景             | 规则                                                  |
| ---------------- | ----------------------------------------------------- |
| 首次加载         | 页面级初始内容使用 `el-skeleton`，避免布局跳动；列表取数沿用表格局部 `v-loading` |
| 刷新、翻页、筛选 | 局部 `v-loading`；表格优先复用 `CbTable`/默认页面能力 |
| 列表空值         | 普通空值与未填写的性别（`SexKinds` 未知）统一显示弱化的 `—`，不留白；只在列表展示层处理，筛选、表单、接口与导出保留原值 |
| 初始空态         | `el-empty` + 创建入口                                 |
| 筛选空态         | `el-empty` + 清除筛选入口                             |
| 页面级错误       | `el-alert` + 重试                                     |
| 操作级反馈       | `ElMessage` 或统一 `Notification`                     |
| 单一轻量确认     | `el-popconfirm`                                       |
| 不可逆或批量操作 | `el-dialog` 或 `ElMessageBox.confirm`                 |
| 图标             | 统一 `@element-plus/icons-vue`                        |
| 工作台入口       | 不设独立「AI 诊断」按钮、卡片、弹窗或抽屉（原 E-03 已废弃，禁止恢复）；系统诊断统一由 AI 助手的「系统诊断」快捷指令承接 |
| 列表行操作       | 查看与编辑二选一：页面非只读且有修改权限时只显示「编辑」，整页只读或无修改权限时只显示「查看」；删除/恢复按各自权限独立显示；列表双击由全局配置 `CubeSetting.EnableTableDoubleClick` 控制，关闭时无动作，开启时与主操作同口径，不得绕过权限 |
| 表单弹层页头     | 弹层内不放面包屑；标题与一句动作提示在桌面同排，提示靠右单行省略；≤760px 提示移到标题下方并最多两行。提示用界面词表，不复用模块简介 |
| 只读查看         | 查看态用只读资料网格展示 `/meta` 字段与字典文案，空值显示弱化的 `—`；不渲染输入框、下拉、开关、日期、上传、必填星号和字段帮助。仅新增 / 编辑态挂载表单控件 |

表单使用 `el-form` / `el-form-item`：默认 label 在上方，失焦和提交时校验，错误信息保留在字段下方。图标按钮必须有 `aria-label` 或 `el-tooltip`。
表单弹层标题与只读资料网格由 `FormSurfaceShell` / `FormContent` 统一提供；查看态是独立展示分支，不通过把编辑控件设为 `disabled` 来模拟只读。

## 交付检查

- [ ] 页面属于四种页面类型之一，或已新增 ADR/规范。
- [ ] 复用了默认页面、Section 或框架组件；没有无理由复制整页。
- [ ] 没有硬编码主题色、第二套图标库或第二套页面栅格。
- [ ] 加载、空态、错误、确认遵守本页预设模式。
- [ ] 浅色与深色主题均已检查。
- [ ] 新的稳定规则已更新本文件；取舍已新增 ADR。
