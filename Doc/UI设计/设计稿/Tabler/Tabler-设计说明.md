# Tabler 皮肤设计说明

> 配套设计稿：[`Tabler-设计稿.html`](Tabler-设计稿.html)（单文件 9 屏，可交互）
> 目标皮肤：`NewLife.Cube.Tabler`（MVC 服务端渲染）
> 版本基线：皮肤当前内置 **Tabler 1.8.1**；设计稿按 **Tabler 1.8.1** 绘制
> 实施状态：**实施中**——目标升级到 1.8.1，P0 页面验收后并入 `NewLife.Cube.Core`
> 日期：2026-12-03

---

## 1. 概述

Tabler 皮肤沿用魔方 MVC 的服务端渲染定位：**没有多标签、没有表格/图表视图切换、没有 SPA 路由守卫**，页面由 Razor 局部视图与后端字段元数据渲染。设计稿把 9 类页面固化为可评审的规格，视觉方向是 Tabler 1.x：

- 极简细边框、紧凑信息密度、浅灰页面底、白色卡片；
- 主色 `#206bc4`，圆角 4/8/12，图标统一 `ti-*`；
- 表头小字号弱色，行高约 40px；
- KPI 用小卡 + 图标 + 趋势数字；
- 暗色主题通过 `data-bs-theme="dark"` 与自定义 `data-theme="dark"` 双写切换。

设计稿是**规格**，不是已实现功能。所有屏均在 HTML 注释中标注对应的真实视图与端点；涉及 API 版专属能力（短信/邮箱登录、忘记密码、账号激活、MFA、OAuth 回跳注册、SSE 实时通知、AI 助手）明确标注“API 版专属，本项目不实现”，不做半成品入口。

### 1.1 设计稿怎么用

1. 双击打开 `Tabler-设计稿.html`，确保可访问 CDN；
2. 顶部工具条切换 9 屏，地址栏 hash 同步（`#screen-login` … `#screen-status`）；
3. 右侧“暗色/浅色”切换主题；“1440 / 2560 / 390”切换预览宽度；
4. 也支持查询参数直达：`?theme=dark&width=1440#screen-list`；
5. 登录/注册、账户中心、设置中心、系统管理里的 Tab 均可点击切换；删除、关闭账号等危险操作有二次确认弹层。

---

## 2. 技术栈与版本

| 资源 | 版本 | 设计稿地址 |
|------|------|------------|
| Tabler Core CSS | **1.8.1** | `https://cdn.jsdelivr.net/npm/@tabler/core@1.8.1/dist/css/tabler.min.css` |
| Tabler Core JS | **1.8.1** | `https://cdn.jsdelivr.net/npm/@tabler/core@1.8.1/dist/js/tabler.min.js` |
| Tabler Icons | **3.34.0** | `https://cdn.jsdelivr.net/npm/@tabler/icons-webfont@3.34.0/dist/tabler-icons.min.css` |
| FontAwesome（菜单图标兼容） | **6.7.2** | `https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/css/all.min.css` |
| ECharts | **6.1.0** | `https://cdn.jsdelivr.net/npm/echarts@6.1.0/dist/echarts.min.js` |

### 2.1 beta19 → 1.8.1 升级点

| 变化 | 影响 | 落地动作 |
|------|------|----------|
| 图标体系升级到 Tabler Icons 3.34（`ti ti-*`） | 菜单/按钮图标统一，FontAwesome 仅作历史菜单图标映射来源 | 建立 `fa-* → ti-*` 映射表；菜单库继续存 Element Plus / FontAwesome 名，渲染时转换 |
| 暗色主题正式化：`data-bs-theme="dark"` + `light-dark()` / OKLCH 令牌 | 不再依赖独立 dark.css；暗色值与浅色同一套变量 | `<html data-bs-theme="light|dark">`，皮肤设置写入本地存储或用户配置 |
| 布局属性改为 `data-bs-navbar-position="combined"` | 默认不会渲染 `navbar-vertical`；侧栏与顶栏并存需要 combined | `_Layout.cshtml` 的 `<html>` 增加该属性 |
| 侧栏折叠从 `sidebar-collapse` 类改为 `navbar-folded` / `data-bs-sidebar` | 折叠后保留图标与 tooltip | 更新 `_Layout_Header` / `_Layout_Menu` 的折叠按钮与脚本 |
| 侧栏宽度由 `--tblr-sidebar-width` 控制 | 15rem = 240px；折叠后自动收窄 | 不再写死 230px/15rem，改用令牌 |
| 卡片、表格、表单组件增强（`card-table`、`table-vcenter`、`form-hint`、`invalid-feedback`） | 减少自定义 CSS | 统一复用 Tabler 类，皮肤样式只保留品牌色与密度微调 |
| CDN 版包含 Bootstrap 5.3 与 Tabler 组件 | 本地静态资源需整体替换 | `NewLife.Cube.Tabler/wwwroot/Content/tabler` 按 1.8.1 整包替换，保留 `site.css` 扩展位 |

> 注意：设计稿使用 CDN 便于评审；皮肤实际发布仍使用 `wwwroot` 内嵌资源（`CubeEmbeddedFileProvider`），升级时不要把 CDN 地址写进 Razor。

---

## 3. 设计令牌

实现位置：皮肤样式表（建议 `wwwroot/Content/tabler/css/cube-tabler.css`）的 `:root` 与 `[data-bs-theme="dark"]`，并对 Tabler 变量做同名覆盖。

| 类别 | 令牌 | 值 | 用途 |
|------|------|----|------|
| 字体 | `--font-sans` | `"PingFang SC","Microsoft YaHei",system-ui,...` | 中文优先 |
| 等宽 | `--font-mono` | `ui-monospace,Consolas,...` | 编号、Json、权限位 |
| 字号 | `--fs-page-title` | 20px | 页面标题 |
| 字号 | `--fs-card-title` | 16px | 卡片标题 |
| 字号 | `--fs-body` | 14px | 正文 |
| 字号 | `--fs-caption` | 12px | 表头、提示、辅助说明 |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32px | 统一间距阶梯 |
| 圆角 | `--radius-sm` | 4px | 徽章、缩略图、输入框内元素 |
| 圆角 | `--radius` | 8px | 卡片、按钮、表单控件 |
| 圆角 | `--radius-lg` | 12px | 大卡片、页面框架（上限 12px） |
| 阴影 | `--shadow-card` | `0 1px 2px rgba(15,23,42,.05)` | 卡片以边框为主 |
| 阴影 | `--shadow-pop` | `0 18px 44px rgba(15,23,42,.18)` | 弹层、抽屉 |
| 品牌 | `--brand` | `#206bc4` | 主按钮、链接、选中态 |
| 品牌 | `--brand-hover` | `#1a5aa6` | 悬停/按下 |
| 品牌 | `--brand-soft` | `#e8f1fb` | 选中底、提示底 |
| 语义 | `--success` | `#2fb344` | 成功、正常、启用 |
| 语义 | `--warning` | `#f59f00` | 待处理、加急、警告 |
| 语义 | `--danger` | `#d63939` | 删除、逾期、错误 |
| 语义 | `--info` | `#4299e1` | 信息提示 |
| 中性 | `--bg-page` | `#f6f8fb` | 页面底 |
| 中性 | `--bg-card` | `#ffffff` | 卡片 |
| 中性 | `--bg-subtle` | `#f8fafc` | 表头、只读块 |
| 中性 | `--border` | `#e3e8ef` | 细边框 |
| 中性 | `--text-1` | `#1f2937` | 主文 |
| 中性 | `--text-2` | `#5a6778` | 次文 |
| 中性 | `--text-3` | `#8b96a8` | 弱文 |

暗色覆盖：`--bg-page:#0f172a`、`--bg-card:#162033`、`--bg-subtle:#1b263a`、`--border:#26324a`、`--text-1:#e6ecf5`、`--text-2:#a9b7cc`、`--text-3:#7b8aa3`，并同步 `--tblr-body-bg`、`--tblr-bg-surface`、`--tblr-border-color`。

Tabler 覆盖：`--tblr-primary:#206bc4`、`--tblr-primary-rgb:32,107,196`（1.8.1 默认是 `#066fd1`，必须覆盖）。

### 3.1 密度与表格

| 项 | 值 |
|----|----|
| 页面底 | 浅灰 `#f6f8fb`，内容最大宽度 `1440px`（`layout-fluid` 下随视口） |
| 表头 | 12px / 600 / `--text-2` / `--bg-subtle` |
| 行高 | 约 40px |
| 单元格内边距 | 上下 6px，左右随 Tabler |
| 列宽 | 数字/枚举 ≥80px，时间 ≥140px，文本自适应；不足时横向滚动 |
| 统计行 | 与表格同列格式，主键列“总计”，数值按 ItemType 格式化 |

---

## 4. 九屏说明

| # | 屏幕 | 锚点 | 覆盖功能 | 关键内容 |
|---|------|------|----------|----------|
| 01 | 登录与账号 | `#screen-login` | A-01~A-08、J-01 | 左品牌 + 右卡片；密码/注册 Tab；图形验证码；第三方/SSO；注册、找回、激活、MFA、OAuth 回跳状态卡并标注 MVC 实现情况 |
| 02 | 壳层与导航 | `#screen-shell` | B-01~B-09、J-02 | 多级菜单、折叠、菜单搜索、面包屑、通知铃铛、用户区、租户切换、≤992px 抽屉示意 |
| 03 | 列表页 | `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏、批量条、9 类查询控件、21 列表格、统计行、分页、空/加载/错误三态、删除/导入/LOV 弹层 |
| 04 | 表单与详情 | `#screen-form` | D-01~D-06、J-02 | 6 组卡片、响应式栅格、全部 ItemType 控件、必填/错误/说明、未保存确认、同屏只读详情 |
| 05 | 工作台 | `#screen-workbench` | E-01、E-02 | 欢迎横幅、4 个 KPI、订单趋势、服务器监控、快捷入口、最近登录、系统/个人信息、Widget 布局工具条 |
| 06 | 通知 | `#screen-notify` | F-01~F-03 | 铃铛下拉、分类 Tab、筛选、未读/已读列表、通知偏好；SSE 标注 API 版专属、轮询兜底 |
| 07 | 个人中心与安全 | `#screen-account` | G-01~G-03 | 资料卡、基本资料、改密、手机/邮箱/第三方绑定、MFA 说明、关闭账号危险区 |
| 08 | 系统管理 | `#screen-admin` | H-01~H-07 | 角色权限树 + 权限位矩阵、数据权限、用户角色分配、设置中心 6 个 Tab、文件管理、无 meta 降级页、特殊页清单 |
| 09 | 状态页 | `#screen-status` | B-08、J-02、J-03 | 401 / 403 / 404 / 429 / 500、加载骨架、空状态，每种状态都有明确出口 |

### 4.1 功能编号映射

- 已覆盖：A-01~A-08、B-01~B-09、C-01~C-11、D-01~D-06、E-01~E-02、F-01~F-03、G-01~G-03、H-01~H-07、J-01~J-04。
- 明确不实现（MVC 不适用或 API 版专属）：B-05 多标签、B-10 手机深度适配（只做基础兼容）、C-12 图表视图切换、C-13 自定义 preset、F-03 SSE、F-04 移动推送、H-06 特殊页细节、I-01 AI 助手。
- 已废弃并禁止恢复：E-03 独立 AI 诊断入口（系统诊断统一由 AI 助手承接）。
- 按配置：A-03 找回、A-04 激活、A-05 MFA、A-06 OAuth 回跳注册、A-07 SSO、B-04 租户、G-03 MFA/关闭账号。

### 4.2 关键取舍

| 取舍 | 结论 | 理由 |
|------|------|------|
| 多标签 | 不实现 | MVC 每次导航都是整页刷新；用浏览器标签页 + 面包屑更稳，避免模拟 SPA 状态 |
| 图表 | 表格上方/下方区域 | 与 MVC `ViewBag.Charts` / `Charts2` 一致，不做“表格/图表”切换 |
| 登录能力 | 只保留真实能力 | 密码 + 注册 + 第三方 + 图形验证码；短信/邮箱/找回/激活/MFA 标注 API 版专属，不放置不可用入口 |
| 删除选中/删除全部 | 保留 | 与 MVC 表单提交 `keys`、查询参数一致；前端分片 ≤100 条 |
| 移动端 | 基础兼容 | 侧栏抽屉、表单单列、表格横滚、工具栏收敛；不做专用手机版 |
| 菜单图标 | `ti` 为主，兼容 `fa` | 菜单库历史数据为 `fa-*`，渲染时映射为 `ti-*`，新图标选择器存 Element Plus 名 |

---

## 5. 落地映射（真实视图文件）

### 5.1 文件清单

| 设计稿区域 | 宿主项目 | 真实文件 |
|------------|----------|----------|
| 壳层框架 | `NewLife.Cube.Tabler` | `Views/Tabler/_Layout.cshtml`、`_Layout_Header.cshtml`、`_Layout_Menu.cshtml`、`_Layout_Menu_Item.cshtml`、`_Layout_Nav.cshtml`、`_Layout_Footer.cshtml` |
| 首页壳层 | `NewLife.Cube.Tabler` | `Views/Tabler/CubeIndex.cshtml`（→ `Main.cshtml`） |
| 列表页 | `NewLife.Cube.Tabler` | `Views/Tabler/List.cshtml`、`_List_Toolbar.cshtml`、`_List_Toolbar_Search.cshtml`、`_List_Data.cshtml`、`_List_Data_Item.cshtml`、`_List_Data_Action.cshtml` |
| 列表通用局部 | `NewLife.CubeNC` | `Views/Shared/_List_Toolbar_Adv.cshtml`、`_List_Toolbar_Batch.cshtml`、`_List_Toolbar_Custom.cshtml`、`_List_Search.cshtml`、`_List_Data_Stat.cshtml`、`_List_Pager.cshtml`、`_DateRange.cshtml` |
| 表单页 | `NewLife.Cube.Tabler` | `Views/Tabler/Form.cshtml`、`_Form_Body.cshtml`、`_Form_Group.cshtml`、`_Form_Item.cshtml`、`_Form_BigText.cshtml`、`_Form_Boolean.cshtml` |
| 表单通用控件 | `NewLife.CubeNC` | `Views/Shared/_Form_String.cshtml`、`_Form_Editor.cshtml`、`_Form_DropDownList.cshtml`、`_Form_ListBox.cshtml`、`_Form_Map.cshtml`、`_Form_File.cshtml`、`_Form_Image.cshtml`、`_Form_Html.cshtml`、`_Form_Markdown.cshtml`、`_Area1~4.cshtml`、`_SelectUser.cshtml`、`_SelectDepartment.cshtml`、`_Suggest.cshtml` |
| 单对象配置页 | `NewLife.Cube.Tabler` / `NewLife.CubeNC` | `Views/Tabler/ObjectForm.cshtml`、`Views/Shared/ObjectForm.cshtml` |
| 登录与账号 | `NewLife.CubeNC` | `Areas/Admin/Views/User/Login.cshtml`、`_Login_Login.cshtml`、`_Login_Register.cshtml`、`_Login_Login3.cshtml`；`Info.cshtml`、`ChangePassword.cshtml`、`Binds.cshtml` |
| 工作台 | `NewLife.CubeNC` | `Areas/Admin/Views/Index/Dashboard.cshtml`；`Widgets/`、`WidgetManager`；布局持久化用 `Parameter`（`Widget.Layout` / `Widget.Enable`） |
| 通知铃铛 | `NewLife.CubeNC` | `Views/Shared/_NotifyBell.cshtml`；`Areas/Admin/Controllers/NotificationRecordController.cs`（`NotifyCount` / `NotifyRecent` / `NotifyMarkRead` / `NotifyMarkAllRead`） |
| 消息中心完整页 | — | **当前无独立视图**；现有为 `ReadOnlyEntityController<NotificationRecord>` 的只读列表。本设计稿定义规格，落地需新增视图或复用列表，不在本次改代码 |
| 系统管理-权限树 | `NewLife.CubeNC` | `Areas/Admin/Views/Role/SetPermission.cshtml` |
| 系统管理-用户角色 | `NewLife.CubeNC` | `Areas/Admin/Views/User/Info.cshtml`（提交 `roleId` + `roleIds`） |
| 系统管理-设置中心 | `NewLife.CubeNC` | `Views/Shared/ObjectForm.cshtml`（`ConfigController<T>`：`CubeSetting` / `SysConfig` / `StarSetting` / `XCodeSetting` / `MailConfig` / `SmsConfig`） |
| 系统管理-文件管理 | `NewLife.CubeNC` | `Areas/Admin/Views/File/Index.cshtml`；`FileController`（`Upload` / `Download` / `Delete` / `Compress` / `Decompress` / `Copy` / `Paste` / `Move`） |
| 无 meta 降级 | `NewLife.CubeNC` | `Views/Shared/ObjectForm.cshtml` / `NoPermission.cshtml` / 特殊页路由 |
| 状态页 | `NewLife.CubeNC` | `Views/Shared/Error.cshtml`、`NoPermission.cshtml` |

### 5.2 端点映射

| 设计稿动作 | 端点 | 说明 |
|------------|------|------|
| 登录页 | `GET /Admin/User/Login` | Razor 独立页，`Layout = null` |
| 获取登录公钥 | `GET /Admin/User/GetLoginKey` | 返回 `challengeId` + `publicKey`，提交前动态获取 |
| 密码登录 | `POST /Admin/User/Login` | 表单字段含 `username` / `password` / `challengeId` / `category=Password` |
| 注册 | `POST /Admin/User/Register` | `CubeSetting.AllowRegister` 控制入口 |
| 退出 | `GET /Admin/User/Logout` | 清理会话并回登录页 |
| 第三方/SSO | `/Sso/Login?name={app}` | 入口由 `OAuthConfig` 可见项与授权类型决定 |
| 个人中心 | `GET /Admin/User/Info/{id}` | 资料、角色、登录次数、上次登录/IP、注册时间 |
| 改密 | `/Admin/User/ChangePassword` | 当前密码 + 新密码 + 确认 |
| 第三方绑定 | `/Admin/User/Binds` | 已绑定/未绑定、绑定/解绑 |
| 壳层租户切换 | `GET /Admin?TenantId={id}` | 系统管理员可切租户 0（系统管理后台），普通用户仅授权租户 |
| 工作台 | `GET /Admin/Index/Dashboard` | WidgetManager 按角色过滤 |
| 角色权限 | `/Admin/Role/SetPermission` | 菜单树 + 权限位 + 数据权限 |
| 通知未读数 | `GET /Admin/NotificationRecord/NotifyCount` | 60 秒轮询 |
| 最近通知 | `GET /Admin/NotificationRecord/NotifyRecent?size=8` | 铃铛下拉 |
| 标记已读 | `POST /Admin/NotificationRecord/NotifyMarkRead` | 单条 |
| 全部已读 | `POST /Admin/NotificationRecord/NotifyMarkAllRead` | 全部 |
| 文件管理 | `/Admin/File/*` | 需 `CubeSetting.EnableFileManager` |
| 特殊页 | `/Admin/Db`、`/Admin/XCode`、`/Admin/Core`、`/Admin/Sys` | `ISpecialPage` / 接口型控制器，走降级说明页 |

> 实体列表端点以各实体控制器实际路由为准（设计稿以 `/Admin/Order` 举例）。不虚构未实现的接口。

---

## 6. 迁移与风险

### 6.1 实施顺序（只改皮肤，不改框架）

1. **替换静态资源**：`NewLife.Cube.Tabler/wwwroot/Content/tabler` 整包升级到 1.8.1（CSS / JS / Icons / vendors），保留 `cube-tabler.css` 作为覆盖层；
2. **改壳层结构**：`_Layout.cshtml` 的 `<html>` 增加 `data-bs-theme`、`data-bs-navbar-position="combined"`，`<body class="layout-fluid">`，`div.page` 内保持 `aside` → `header` → `page-wrapper` 顺序；
3. **改菜单/顶栏**：`_Layout_Header.cshtml`、`_Layout_Menu.cshtml`、`_Layout_Menu_Item.cshtml` 改用 `ti-*`，接入 `fa-* → ti-*` 映射与 `navbar-folded`；
4. **改列表/表单局部**：统一 `card` / `card-table` / `table-vcenter` / `form-label` / `form-hint` / `invalid-feedback`，移除 beta19 旧的 `form-group`、`col-form-label text-end` 写法；
5. **补配置与工作台**：`ObjectForm.cshtml` 分组卡片、`Dashboard.cshtml` KPI/图表/布局工具条；
6. **逐屏验收**：按本设计稿 9 屏逐项对照，记录到皮肤功能自查表。

### 6.2 风险

| 风险 | 影响 | 规避 |
|------|------|------|
| 1.8.1 布局依赖 `data-bs-navbar-position` | 不加属性侧栏不渲染；只加 vertical 会隐藏顶栏 | 使用 `combined`；`_Layout.cshtml` 与设计稿一致 |
| 1.8.1 使用 OKLCH / `light-dark()` | 老浏览器（旧 Edge/IE 模式）颜色异常 | 明确浏览器基线；必要时提供 `@supports not (color: oklch(...))` 回退色 |
| 静态资源整包替换 | 内嵌资源清单、`EmbeddedResource Include="wwwroot\**\*"` 需重新构建 | 替换后跑一次完整构建与页面冒烟 |
| Tabler 组件依赖（Tom Select / Litepicker） | 版本不匹配导致下拉/日期失效 | 使用 1.8.1 配套 vendors，不混用 beta19 |
| 菜单图标历史数据为 `fa-*` | 直接渲染 `ti-*` 会出现空图标 | 渲染层统一映射；图标选择器新值存 Element Plus 名 |
| 暗色主题用户偏好 | 服务端渲染首屏闪烁 | 在 `<head>` 内联脚本读取 localStorage 并尽早设置 `data-bs-theme` |
| 21 列表格 | 1440px 下必须横向滚动 | 保持最小列宽，不压缩列头；移动端允许横向滚动 |
| 删除全部 | 误操作风险 | 二次确认 + 输入“删除全部” + 无查询条件时禁用 |
| 文件管理 | 路径穿越/上传风险 | 文件名白名单、路径规范化、类型/大小限制、服务端二次校验 |
| 消息中心完整页缺失 | 设计稿有、实现无 | 先复用只读通知列表 + 铃铛；新增独立页时按本设计稿落地 |

### 6.3 不做的事

- 不引入前端构建链（Vue/React/TS）；
- 不实现多标签、图表视图切换、AI 助手、SSE；
- 不修改 `NewLife.CubeNC` 的控制器/实体/接口；
- 不为“设计稿预览”增加任何 NuGet 依赖。

---

## 7. 验收清单

### 7.1 设计稿自检

- [x] 单文件、UTF-8、`lang="zh-CN"`、`meta description`、标题“Tabler 皮肤设计稿 - 魔方”；
- [x] 9 个 `<section class="screen">`，id 分别为 `screen-login` / `screen-shell` / `screen-list` / `screen-form` / `screen-workbench` / `screen-notify` / `screen-account` / `screen-admin` / `screen-status`；
- [x] 每屏屏首 `.spec-bar`，含功能编号、标题、用途；
- [x] `<section>` 开闭数量一致，`<div>` 开闭一致，无重复 id；
- [x] `:root` 令牌逐项注释；暗色 `[data-theme="dark"]` 与 `data-bs-theme` 双写；
- [x] 工具条 9 屏按钮 + 明暗切换 + 1440/2560/390 宽度示意 + hash 同步；
- [x] 登录屏含密码/注册/验证码/第三方/语言，状态卡标注 MVC 实现情况；
- [x] 壳层含多级菜单、折叠、菜单搜索、面包屑、用户区、铃铛、租户切换、响应式抽屉；
- [x] 列表页含工具栏、批量条、9 类查询控件、21 列表格、统计行、分页、空/加载/错误；
- [x] 表单页含 6 组卡片、响应式栅格、全部 ItemType、必填/错误/说明、未保存确认、只读详情；
- [x] 工作台、通知、个人中心、系统管理、状态页内容完整；
- [x] 真实中文数据，无 lorem / TODO / 占位文案（输入框 `placeholder` 属正常交互提示）；
- [x] 危险操作（删除、批量删除、删除全部、关闭账号）均有二次确认；
- [x] 图标按钮带 `aria-label`，全局 `:focus-visible` 可见；
- [x] ≤992px 侧栏抽屉、单列表单、表格横滚、工具栏收敛。

### 7.2 实现验收（后续按屏落地时）

- [ ] A-01 登录页能力开关、RSA 加密、图形验证码、错误/限流提示；
- [ ] A-02 注册、A-08 退出；
- [ ] B-01/B-02 多级菜单、权限过滤、图标映射、高亮、面包屑；
- [ ] B-03 用户区、B-04 租户切换、B-06 菜单搜索、B-07 主题/语言；
- [ ] B-08 401/403/404/429/500 与空/加载；
- [ ] C-01~C-11 列表、查询、列设置、导入导出、批量、统计行；
- [ ] D-01~D-06 表单/详情、校验、附件、单对象配置；
- [ ] E-01/E-02 工作台与布局保存；
- [ ] F-01/F-02 铃铛与消息中心（SSE 标注不实现）；
- [ ] G-01/G-02 个人中心、改密、绑定；
- [ ] H-01~H-05 通用实体页、权限树、角色分配、设置中心、文件管理；
- [ ] H-07 无 meta 降级页不白屏、不 404；
- [ ] 暗色主题全屏对比度检查；
- [ ] 1440 / 2560 / 390 三档宽度逐屏检查；
- [ ] 键盘 Tab 顺序、Enter 提交、焦点态；
- [ ] 有权限/无权限按钮显隐与后端二次校验一致。

---

## 8. 附：设计稿文件结构

```
<section id="screen-login">     登录与账号（独立 Razor 页，无壳层）
<section id="screen-shell">     壳层与导航（完整 aside + header + page-wrapper）
<section id="screen-list">      列表页（共用壳层，由脚本复制 02 屏）
<section id="screen-form">      表单与详情（共用壳层）
<section id="screen-workbench"> 工作台（共用壳层）
<section id="screen-notify">    通知（共用壳层）
<section id="screen-account">   个人中心与安全（共用壳层）
<section id="screen-admin">     系统管理（共用壳层）
<section id="screen-status">    状态页（共用壳层）
```

> 内容屏共用壳层由设计稿脚本从 02 屏克隆（仅预览用），实现上对应 `_Layout.cshtml` 的共享局部视图，不产生 9 份重复 Razor 标记。

---

## 9. 实施记录（2026-12-04）

### 9.1 已实施

- **资源**：Tabler 从 `1.0.0-beta19` 升级到 `1.8.1`，只保留 `tabler.min.css`、`tabler.min.js`、Litepicker 等实际使用资源；图标改用 Core 已有 FontAwesome，总体积约 1.0MB。
- **内置**：视图与资源迁入 `NewLife.Cube.Core`，`DefaultUIConfigureOptions` 注册 Theme/Skin；`NewLife.Cube.Tabler` 包改为兼容 shim。
- **壳层**：采用设计稿的侧栏 + 顶栏 `data-bs-navbar-position="combined"` 布局；`_Layout_Sidebar` 渲染深色侧栏、递归菜单与折叠按钮，`_Layout_Header` 承载通知铃铛、用户菜单与移动端侧栏开关；≤991px 侧栏转为抽屉（遮罩 + Esc 关闭），不再占据页面顶部；`/Admin` 对 Tabler 皮肤重定向到 `StartPage`，避免只渲染服务器信息。
- **内容页**：加载 `ace-ui.css` 复用 ACE 已打磨的工作台/表格/表单/用户中心组件样式，形成“Tabler 外壳 + Cube 内容组件”的混合视觉；内容主题未单独配置时跟随 `Skin`，只切换皮肤也能整体生效。
- **兼容**：补充 Bootstrap 3 遗留类（`form-group`/`control-label`/`panel`/`pagination`/`glyphicon`）到 Tabler CSS，修正列表工具栏、分页器、布尔图标与 ECharts 加载路径。

### 9.2 未实施（后续）

- 暗色主题切换、完整 ItemType 控件对齐、通知中心/账户中心/系统管理专用页。
- Tabler 专属自动化 E2E（当前完成手工浏览器验证：侧栏壳层、用户中心、工作台、用户列表、用户新增表单）。

### 9.3 验证

- 构建：`NewLife.CubeNC` net10.0 与 `NewLife.Cube.Tabler` shim 均 0 警告 0 错误。
- 浏览器实测：Tabler 侧栏 + 顶栏壳层、用户中心、工作台 KPI/图表/系统信息、用户列表、用户新增表单正常渲染；1440px 侧栏常驻，390px 侧栏为抽屉且可开合；图标字体与分页器正常。
- 已知缺口：列表搜索区的角色多选仍为原生 listbox；部分区域搜索控件未加标签。

---

（完）

---

## 10. 内容页视觉精修（2026-12-04）

**目标**：Tabler 外壳（侧栏 + 顶栏 combined）保持不变，把内容页从“能显示”提升到与 ACE 同级的三皮肤之一。

### 10.1 卡片与工具栏

- 内容页统一 `.cube-page` 白卡（1px 边框、12px 圆角、淡投影、16px 内边距），列表与表单都在卡内；
- 工具栏语义与 ACE 对齐：添加＝`#2fb344` 实底、批量＝中性描边、查询＝`#206bc4`、高级＝主色描边；搜索框内嵌放大镜；
- 表头 12.5px 灰字 + 排序列尾 `fa-sort-desc` 绝对定位；表头线、行线沿用 Cube 令牌。

### 10.2 表单页（本轮补齐的关键缺口）

| 缺口 | 现象 | 修复 |
| --- | --- | --- |
| 无提交按钮 | `EditForm/AddForm/Form` 直接用卡片，**没有保存/取消** | 三个视图补 `PageSetting.NavView` 标签页 + `_Form_Action` 按钮区 |
| 按钮竖排 | `_Form_Action` 用 BS3 栅格（`col-*` + 空 label 占位），Tabler 下逐行堆叠 | `.form-actions` 改 flex：警示操作靠左、保存/取消靠右，按钮 36px 高 |
| 开关丢失 | Tabler 1.8 已删除 `.custom-switch`，布尔字段退化成原生小方框 | `_Form_Boolean` 改用 Bootstrap 5 `form-check form-switch` 结构 |
| 字段名外泄 | 旧开关旁输出了 `MailVerified` 等英文内部字段名 | 移除该描述节点，说明文字统一走字段 `DisplayName`/描述 |
| 下拉缩成小方块 | 枚举/部门下拉只有内容宽度 | 表单列内 `select` 撑满列宽；多选框给最小高度并可滚动 |
| 日期图标独占一行 | 共享视图把 `input-group-addon` 与输入框平级输出 | addon 绝对定位叠进输入框左侧，输入框补左内边距 |

### 10.3 验证

- `dotnet build NewLife.CubeNC -f net10.0`：0 警告 0 错误；
- 浏览器实测（1440×900，用户编辑/新增页）：标签页、卡片、开关、下拉、日期图标、按钮层级全部到位；
- 已知遗留：列表搜索区的角色多选仍是原生 listbox（无标签化改造），暗色主题未实现。

---

## 11. 列表页与主题跟随修复（2026-12-04 二次精修）

### 11.1 列表页

- 恢复 `List.cshtml` 的 `.cube-page` 卡片包裹（内容页与 ACE/layui 同一卡片语言），工具栏、表格、分页都在卡内。
- `_List_Data` 补空状态行（`No data` / `Try adjusting the search conditions`），并本地化“全选”提示。
- `_List_Data_Action` 的查看/编辑/删除/恢复文案改走 `L.T`，保留 Tabler 的 `btn btn-xs` 胶囊样式；英文界面不再出现中文按钮。
- 宽表适配：17 列在 1440 视口下靠收紧单元格内边距 + 12.5px 字号完整放下；仍溢出时 `.table-responsive` 提供 8px 细滚动条，操作列 `position: sticky; right: 0` 常驻右侧。
- 工具栏在 240px 侧栏挤压下按三行紧凑排布（操作 / 筛选 / 关键字+查询+高级），多选框压成单行可滚动，关键字框保留内嵌放大镜。

### 11.2 主题跟随

- 修复“只配 `Skin` 不配 `Theme` 时内容页仍为 ACE”：共享内容视图统一改用 `ThemeHelper.GetTheme()`（`Theme` → `Skin` → ACE）。

### 11.3 已知缺口

- 列表工具栏的角色多选仍是原生 `select[multiple]`（无插件化下拉），仅做了单行化与宽度约束（IMP-TABLER-02）。
- Tabler 专属自动化 E2E 仍未建立（IMP-TABLER-03），当前由全量 MVC E2E + 手工浏览器验证覆盖。

### 11.4 表单细节（2026-12-04 三次精修）

- 必填星号跟随 `FieldItem.Required`（CSS 伪元素输出，不改标签文本），校验提示改为字段下方红字 + 图标，地区级联控件撑满列宽。

### 11.5 壳层补全（2026-12-04 四次精修）

- 顶栏新增菜单搜索（`_MenuSearch` + `page` 模式整页跳转 + `Ctrl+K`），并在 `Dashboard` 落地页下发搜索数据；用户菜单与无障碍文案改走 `L.T`。
- 菜单搜索结果点击错位（循环闭包捕获最后一项）与悬停滚动问题已修复，ACE/Tabler 共用同一份脚本。

### 11.6 状态页（2026-12-04 五次精修）

- 新增 Tabler 版 `Error`/`NoPermission` 主题视图，复用共享 `status-card`（图标 + 标题 + 说明 + RequestId/Uri + 返回/首页），图标底色用 Tabler 蓝；错误堆栈限高滚动。

### 11.7 详情页（2026-12-04 六次精修）

- 详情页字段区用 `fieldset disabled` 只读呈现（浅灰底、保留正文色），卡片下方补「编辑 / 返回上一页」，与设计稿的只读详情视图一致。

### 11.8 用户中心与多选（2026-12-04 七次精修）

- BS3 栅格表单（用户中心、改密页）在 Tabler 下补回"标签与控件同行"：`.form-horizontal .form-group` 改 flex 行、补列间距、`control-label` 右对齐，输入组不换行且 addon 拉伸。
- 新增 `cube-multiselect.js`：把原生 `select[multiple]` 包装为"按钮 + 复选面板"（全选/清空/筛选、Esc 关闭、外部点击关闭），原生控件隐藏但仍提交；列表筛选与表单角色多选统一入口，替代原生 listbox（关闭 IMP-TABLER-02）。
- 修正 `select.multiselect` 单值下拉误用多选样式导致的高度异常；宽表单元格长文本省略；列表头像圆形化；工具条两段式布局。

### 11.9 壳层、页脚与表格档位（2026-12-07 补齐）

| 缺口 | 现象 | 修复 |
| --- | --- | --- |
| 用户菜单能力缺项 | 只有个人信息 / 我的租户 / 系统设置 / 注销，找不到改密与消息 | `_Layout_Header.cshtml` 补「安全中心（改密）/ 通知 / 系统首页」，全部走 `L.T` + Tabler Icons |
| 页脚模板残留 | 仍输出 Tabler 官方模板的 Documentation / License / Source code 三个 `href="#"` 假链接 | `_Layout_Footer.cshtml` 去掉假链接，后台页脚只保留「帮助文档」（newlifex.com/cube）+「源代码」（GitHub 仓库）与运行信息；版权与备案由首页、登录页的 `_Footer` 展示 |
| 表格档位不跟随 | `CubeSetting.TableStyle/TableDensity` 只有 ACE 消费，Tabler 不响应 | `_Layout.cshtml` 按同一规范化规则注入 `cube-table-light\|standard\|grid`、`cube-density-compact\|normal`；`cube-tabler.css` 补轻量/网格两档与适中行高 |
| 设置中心页签 | 页签容器无卡片样式，选中态不明显 | `cube-tabler.css` 为 `_Object_Nav` 的 `.navbar` 补卡片、圆角与主色选中态 |

- 验证：`dotnet build CubeSSO -c Debug` 0 警告 0 错误；E2E `Category=TablerUi` 17 例通过（含新增 TC-TABLER-012 用户菜单、TC-TABLER-013 页脚、TC-TABLER-014 表格档位）。
