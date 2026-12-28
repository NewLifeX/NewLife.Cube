# Blazor 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03
>
> 配套设计稿：[Blazor-设计稿.html](Blazor-设计稿.html)
>
> 设计依据：《[皮肤设计规范](../../皮肤设计规范.md)》§2~§9、《[皮肤功能清单](../../皮肤功能清单.md)》、《[设计稿基线约定](../README.md)》。
>
> 设计稿即规格：后续按本说明逐项实现，结构、字段、状态与交互可直接映射到 `NewLife.Cube.Blazor` 代码。

## 1. 概述与定位

Blazor 皮肤是魔方第二代 MVC 体系里的**实验冻结皮肤**，用 .NET 10 Blazor Server 提供全 C# 组件化体验，不追求与第三代 SPA 皮肤功能对齐。

| 项目 | 定位 |
|------|------|
| 状态 | 实验、冻结。只做保守修复，不承接新功能 |
| 运行方式 | Blazor Server（SignalR Circuit），页面由 `CubeIndex.cshtml` 承载 `MainLayout` |
| 适用场景 | 内网管理后台、需要全 C# 技术栈的团队、验证 Blazor 组件化壳层 |
| 不适用场景 | 公网高并发、弱网移动端、需要多标签/图表视图切换/SSE 的 SPA 场景 |
| 登录 | 仍由 Razor 服务端页承载（密码 + 注册 + 第三方入口 + 图形验证码），不放进 Blazor Circuit |
| 数据与权限 | 完全复用 MVC 的菜单、实体控制器、字段集、权限位与 Widget 工作台 |

### 1.1 设计取舍（自主决策）

1. **保留 Razor 登录**：密码、验证码、OAuth 回跳在服务端页处理，避免在 Circuit 中传输密码，也减少 Blazor 与 Cookie 认证的耦合。
2. **取消多标签**：现有 `MainLayout.razor` 用 `<Tab>` 托管页面，但本皮肤按冻结定位不提供多标签工作区，设计稿壳层没有 Tab 条。
3. **不虚构接口**：后端没有的能力（短信/邮箱登录、MFA、OAuth 回跳注册、SSE、通知偏好持久化）在界面标注“API 版专属，本项目不实现”或“待扩展”，不新增端点。
4. **图表只用于预览**：设计稿用 ECharts 6.1.0 渲染工作台曲线与角色分布；落地优先使用 BootstrapBlazor `Chart`（随 NuGet 静态资源），不额外引入 CDN。
5. **自绘轻量主题层**：不复制 BootstrapBlazor 官方 Demo 的整套 CSS，只保留令牌、壳层与业务组件样式，降低后续升级负担。
6. **移动端先保证不破版**：≤992px 侧栏变抽屉、表单单列、表格横滚、工具栏收敛；不承诺 SPA 级手机优先体验。

## 2. 技术栈与版本

| 层 | 选型 | 版本/说明 |
|----|------|-----------|
| 运行时 | .NET | 设计目标 .NET 10；项目实际多目标 `net6.0;net7.0;net8.0;net9.0;net10.0;net11.0` |
| 组件库 | BootstrapBlazor | 11.0.1（NuGet 静态资源，不走 CDN） |
| CSS | Bootstrap | 5.3.9（设计稿 CDN） |
| 图标 | Bootstrap Icons | 1.13.1 |
| 图标兼容 | Font Awesome Free | 6.7.2（兼容菜单库里的 `fa-*` 图标名） |
| 图表 | ECharts | 6.1.0（仅设计稿预览） |
| 语言 | C# | `LangVersion=latest`，file-scoped namespace |
| 渲染 | Blazor Server | `AddServerSideBlazor()` + `MapBlazorHub()`（`BlazorService.cs`） |

> 设计稿 CDN 固定版本仅用于离线评审；生产环境的 BootstrapBlazor CSS/JS 来自 NuGet 包内静态资源（`wwwroot/Content/css/bootstrap.blazor.bundle.min.css`、`wwwroot/Content/js/bootstrap.blazor.bundle.min.js`）。

## 3. 设计令牌

落地时迁移到 `NewLife.Cube.Blazor/wwwroot/Content/css/site.css` 的 `:root`，暗色写在 `[data-theme="dark"]`。

| 类别 | 令牌 | 取值 | 用途 |
|------|------|------|------|
| 主色 | `--brand` | `#712cf9` | 主按钮、链接、激活菜单、KPI 图标 |
| 主色深/浅 | `--brand-600` / `--brand-100` / `--brand-soft` | `#5b21d6` / `#e9ddff` / `#f1eaff` | hover、描边、浅紫底 |
| 成功 | `--success` / `--success-bg` | `#16a34a` / `#e9f8ef` | 启用、成功提示 |
| 警告 | `--warning` / `--warning-bg` | `#d97706` / `#fff6e8` | 待审核、限流、未保存 |
| 危险 | `--danger` / `--danger-bg` | `#dc2626` / `#fdecec` | 删除、锁定、关闭账号 |
| 信息 | `--info` / `--info-bg` | `#0284c7` / `#e8f4fd` | 普通提示、链接型信息 |
| 页面底 | `--bg-page` | `#f5f6fa` | 内容区背景 |
| 卡片 | `--bg-card` | `#ffffff` | 卡片、侧栏、表格 |
| 弱背景 | `--bg-subtle` / `--bg-hover` / `--bg-active` | `#f8f9fc` / `#f2f3f7` / `#ececf3` | 表头、hover、选中 |
| 边框 | `--border` / `--border-strong` | `#e6e8ef` / `#d5d9e4` | 卡片边框、控件边框 |
| 文字 | `--text-1` / `--text-2` / `--text-3` | `#1f2430` / `#5a6172` / `#8b92a4` | 主文/次文/弱文 |
| 字体 | `--font-sans` | `"PingFang SC","Microsoft YaHei",system-ui,...` | 中文系统字体栈 |
| 等宽 | `--font-mono` | `"JetBrains Mono","Cascadia Code",Consolas,...` | ID、金额、时间、Json |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-caption` | `20 / 16 / 14 / 12 px` | 页面/卡片/正文/辅助 |
| 间距 | `--sp-1` ~ `--sp-6` | `4 / 8 / 12 / 16 / 24 / 32 px` | 统一 4 的倍数 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | `4 / 8 / 12 px` | 不超过 12px |
| 阴影 | `--shadow-card` / `--shadow-pop` | 轻卡片阴影 / 柔和弹层阴影 | 卡片优先边框 |
| 结构 | `--sidebar-w` / `--sidebar-w-collapsed` / `--topbar-h` | `260 / 68 / 56 px` | 壳层尺寸 |
| KPI | `--kpi-purple/blue/cyan/orange/green` | 浅紫/浅蓝/浅青/浅橙/浅绿 | KPI 柔和底 |

暗色令牌保持同一语义，仅替换取值：页面底 `#12141a`、卡片 `#1b1e26`、主色 `#9a6bff`。

## 4. 九屏说明

| 屏 | 锚点 | 功能编号 | 内容要点 |
|----|------|----------|----------|
| 登录与账号 | `#screen-login` | A-01~A-08、J-01 | 左品牌 + 右登录卡；密码、图形验证码、第三方入口；注册/找回/激活/MFA 状态卡标注实现与不实现 |
| 壳层与导航 | `#screen-shell` | B-01~B-04、B-06~B-09、J-02 | 浅色侧栏、多级菜单、激活左侧主色条、折叠、面包屑、菜单搜索、通知铃铛、用户菜单、租户切换 |
| 列表页 | `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏、批量条、8 类查询控件、全部 ItemType 表格、统计行、分页、空/加载/错误、删除确认 |
| 表单与详情 | `#screen-form` | D-01~D-06、J-02 | 分组卡片、响应式栅格、地区级联/时长/文件图片/富文本/Markdown/Json/颜色/图标/密码/LOV/多选/树选择、必填与错误、未保存确认、只读详情 |
| 工作台 | `#screen-workbench` | E-01、E-02 | 问候横幅、5 张 KPI、监控曲线、角色分布、快捷入口、最近登录、服务器信息、个人信息、最近日志；卡片拖动/隐藏/保存/重置 |
| 通知 | `#screen-notify` | F-01~F-03、J-02 | 分类、未读数、全部已读/标记/删除、通知偏好、实时连接说明；SSE 标注 API 版专属 |
| 个人中心与安全 | `#screen-account` | G-01~G-03、J-02 | 个人名片、资料编辑、安全中心、第三方账号只读展示、关闭账号与二次确认；MFA 与 OAuth 回跳绑定/解绑禁用并标注 |
| 系统管理 | `#screen-admin` | H-01~H-07、J-02 | 角色权限树、用户角色分配、设置中心 Tabs、文件管理、无 meta 降级页、其它系统页入口 |
| 状态页 | `#screen-status` | B-08、J-02、J-03 | 401/403/404/429/500/503、加载/空/网络中断、权限按钮、Toast、请求与安全说明 |

## 5. 落地映射

### 5.1 现有文件与设计模块

| 设计模块 | 现有文件 | 落地方式 |
|----------|----------|----------|
| 壳层 / 顶栏 / 侧栏 | `NewLife.Cube.Blazor/Views/Blazor/MainLayout.razor`、`MainLayout.razor.cs` | 保留 `Menu` 数据源与点击回调；样式改为设计令牌；移除 `<Tab>` 多标签 |
| 页面承载 | `Views/Blazor/CubeIndex.cshtml`、`CubeMain.cshtml`、`Views/Shared/_BlazorLayout.cshtml` | 继续用 `ServerPrerendered`；保留 `blazor.server.js` 与 BootstrapBlazor 静态资源 |
| 列表 | `Views/Blazor/List.razor`、`List.razor.cs` | 由反射调用动作改为强类型页面组件 + `Table<User>`；列由后端字段集驱动 |
| 登录 | Razor：`Areas/Admin/Controllers/UserController.Login/Register/GetLoginKey`、`DrawingCaptchaService` | 不改 Blazor 壳层；登录能力读取 `/Admin/Cube/GetLoginConfig` |
| 工作台 | Razor：`Areas/Admin/Index/IndexController.Dashboard`、`WidgetManager` | 新增 `Dashboard.razor` 消费 Widget 元数据；图表用 `Chart` 组件 |
| 通知 | `Areas/Admin/Controllers/NotificationRecordController` | 新增 `NotifyBell.razor` + `NotifyCenter.razor`；复用 Count/Recent/MarkRead/MarkAllRead |
| 个人中心 | `Areas/Admin/Controllers/UserController.Info/ChangePassword/Binds/CloseAccount` | 新增 `Profile.razor`，表单校验与保存复用服务端动作 |
| 系统管理 | `RoleController`、`MenuController`、`FileController`、`Cube/Core/Sys/MailConfig/SmsConfig/OAuthConfig` | 新增 `RolePermission.razor`、`Settings.razor`、`FileManager.razor` |
| 状态页 | `Views/Shared/NoPermission.cshtml`、`Error.cshtml` | 保留 Razor 视图；Blazor 内部异常用统一状态组件兜底 |

### 5.2 BootstrapBlazor 组件映射

| 设计元素 | 组件 | 说明 |
|----------|------|------|
| 数据表格 | `Table<TItem>` | 列配置、排序、分页、多选、统计行、行样式回调 |
| 查询区 | `Input` / `Select` / `MultiSelect` / `DatePicker` / `TreeSelect` | 控件由字段类型决定；地区级联可用 `Select` 组合 |
| 编辑表单 | `ValidateForm<TModel>` + `EditForm` | 必填、字段错误、保存反馈 |
| 分组卡片 | `Card` | 基本信息 / 扩展信息 / 详情 |
| 弹窗确认 | `Dialog` / `Modal` | 删除、批量删除、删除全部、关闭账号、未保存离开 |
| 上传 | `Upload` | 头像、附件；限制类型与大小 |
| 树选择 / 权限树 | `Tree` | 部门选择、角色权限、数据权限 |
| 穿梭框 | `Transfer` | 通知渠道、角色组 |
| 页签 | `Tab` | 设置中心分类 |
| 消息反馈 | `Message` / `Toast` | 保存、删除、导入结果 |
| 移动端侧栏 | `Drawer` | ≤992px 抽屉菜单 |
| 图表 | `Chart` | 工作台监控与角色分布（ECharts 封装） |

### 5.3 后端端点清单（均为现有能力）

- 登录与账号：`/Admin/User/Login`、`/Admin/User/Register`、`/Admin/User/GetLoginKey`、`/Admin/User/Logout`、`/Admin/Cube/GetLoginConfig`
- 壳层：`/Admin/Index/GetMenuTree`（`CubeIndex.cshtml` 的 `ViewBag.Menus` / `ViewBag.MenuSearch`）、`/Admin?TenantId={id}`
- 实体列表/表单：`EntityController` 的 `Index/Add/Edit/Detail/Delete`、`Export/Import/DeleteSelect/DeleteAll`
- 工作台：`/Admin/Index/Dashboard`、`/Admin/Index/MonitorData`、`/Admin/Index/SaveOrder`、`/Admin/Index/HideWidget`、`/Admin/Index/ResetLayout`（独立 AI 诊断已废弃并禁止恢复，系统诊断由 AI 助手承接）
- 通知：`/Admin/NotificationRecord/NotifyCount`、`NotifyRecent`、`NotifyMarkRead`、`NotifyMarkAllRead`
- 个人中心：`/Admin/User/Info/{id}`、`/Admin/User/ChangePassword`、`/Admin/User/Binds`、`/Admin/User/CloseAccount`
- 系统管理：`/Admin/Role`、`/Admin/Menu`、`/Admin/User/Info`、`/Admin/Cube`、`/Admin/Core`、`/Admin/Sys`、`/Admin/MailConfig`、`/Admin/SmsConfig`、`/Admin/OAuthConfig`、`/Admin/File/*`
- 文件：`/Admin/File/Index`、`Upload`、`Download`、`Delete`、`Compress`、`Decompress`、`Copy`、`Paste`、`Move`

## 6. 迁移与风险

| 风险 | 影响 | 应对 |
|------|------|------|
| BootstrapBlazor 11 升级 | 组件参数、CSS 变量、静态资源路径变化 | 固定 11.0.1；升级前跑壳层/列表/表单回归；主题层只依赖稳定类名 |
| .NET 多目标 net6.0~net11.0 | Blazor Server API 与预渲染行为差异 | 以 .NET 10 为主验证；低版本用条件编译或降级路径；CI 至少覆盖 net8/net10 |
| 无统一字段元数据 | `List.razor` 无法推断列、类型、宽度与权限 | 先补字段元数据契约（列名、ItemType、宽度、对齐、权限、操作），否则走 H-07 降级页 |
| MVC 能力边界 | 无多标签、无图表视图切换、无 SSE、无短信/邮箱/MFA/OAuth 回跳 | 设计稿明确标注；不新增虚构接口；保持冻结定位 |
| 通知中心不完整 | 现有后端只有 Count/Recent/MarkRead/MarkAllRead | 先做铃铛与最近消息；完整分类/删除/偏好需先补后端 |
| 工作台组件迁移 | Widget 元数据与 Blazor 渲染模型不同 | 保留 `WidgetManager` 数据源，新增 Blazor 卡片映射；按角色/AdminOnly 过滤 |
| 登录与 Circuit 耦合 | Blazor 页面中的登录态刷新可能不同步 | 登录/退出仍走 Razor 整页跳转，Circuit 重新建立 |
| 暗色主题 | 部分 Bootstrap 组件默认色不跟随令牌 | 主题层覆盖控件变量；设计稿只使用自定义类 |
| 图标兼容 | 菜单库存 `fa-*`，组件库用 `bi` | 建立 `fa-*` → `bi` 映射表；无法映射时保留 FontAwesome |
| 移动端 | 表格宽、侧栏抽屉、工具栏收敛 | 表格横滚、查询单列、操作列图标化；390 预览已固化 |

## 7. 验收清单

### 7.1 设计稿自身

- [x] 单文件、UTF-8、`lang="zh-CN"`、meta description、标题“Blazor 皮肤设计稿 - 魔方”
- [x] 固定工具条：9 屏按钮 + 明暗切换 + 1440/2560/390 宽度示意，切屏同步 hash
- [x] 九个 `section.screen`：`screen-login`、`screen-shell`、`screen-list`、`screen-form`、`screen-workbench`、`screen-notify`、`screen-account`、`screen-admin`、`screen-status`
- [x] 每屏 `.spec-bar` 功能编号 + 标题 + 用途
- [x] `:root` 令牌逐项注释，暗色 `[data-theme="dark"]`
- [x] 登录：品牌区 + 登录卡、密码/验证码/第三方/语言、注册/找回/激活/MFA 状态卡及实现标注
- [x] 壳层：多级菜单、图标、高亮、折叠、面包屑、菜单搜索、用户下拉、通知铃铛、租户切换
- [x] 列表：8 类查询控件、折叠/重置、全部 ItemType、批量条、统计行、分页、空/加载/错误、删除确认
- [x] 表单：分组卡片、响应式栅格、全控件覆盖、必填/说明/错误、未保存确认、底部操作栏、同屏只读详情
- [x] 工作台、通知、个人中心与安全、系统管理（权限树/角色分配/设置 Tabs/文件管理/无 meta 降级）、状态页
- [x] 真实中文数据，无拉丁占位文、无待办占位、无 `{{}}` 占位
- [x] 响应式：≤992px 侧栏抽屉、表单单列、表格横滚、工具栏收敛
- [x] HTML 注释标注 BootstrapBlazor 组件与后端端点；危险操作二次确认；`aria-label` / `focus-visible`
- [x] CDN 固定版本：Bootstrap 5.3.9、Bootstrap Icons 1.13.1、Font Awesome 6.7.2、ECharts 6.1.0

### 7.2 实现验收（后续）

- [ ] 壳层：菜单权限过滤、当前高亮、面包屑、菜单搜索、折叠/抽屉、通知铃铛、用户区、租户切换
- [ ] 列表：字段元数据契约落地后，列宽/对齐/ItemType/统计行/批量条/导入导出/删除全部全部可用
- [ ] 表单：`ValidateForm` 校验、`fieldErrors` 定位、上传/树/穿梭框/富文本/Markdown/Json/颜色/图标可用
- [ ] 工作台：Widget 按角色渲染、监控轮询、布局拖动/隐藏/保存/重置
- [ ] 通知：未读数轮询、最近消息、标记已读、全部已读
- [ ] 个人中心：资料、改密、绑定、第三方、关闭账号；MFA 入口按配置隐藏
- [ ] 系统管理：角色权限保存、用户角色分配、设置中心保存、文件管理、无 meta 降级
- [ ] 状态页：401/403/404/429/500/503 与加载/空/错误/Toast
- [ ] 暗色与 390/992/1440/2560 回归；无横向溢出
- [ ] 无障碍：图标按钮 `aria-label`、焦点可见、表单 label 关联

## 8. 自检结果

| 检查项 | 结果 |
|--------|------|
| `<section>` / `</section>` | 9 / 9 |
| 屏 id | 9 个，全部匹配约定 |
| 行数 / 大小 | 4,125 行 / 约 351 KB（含 CSS 与注释） |
| 拉丁占位 / 待办占位 | 0 |
| 标签闭合 | HTMLParser 校验通过，无未闭合标签 |
| 控制台错误 | 仅 favicon（已加 data URI 图标） |
| 链接 | 屏内锚点与 CDN 均为真实地址；后端路径为现有控制器动作 |

> 自检命令（可重跑）：用浏览器打开设计稿，工具条逐屏切换；或在仓库根目录执行 `start Doc/UI设计/设计稿/Blazor/Blazor-设计稿.html`。
