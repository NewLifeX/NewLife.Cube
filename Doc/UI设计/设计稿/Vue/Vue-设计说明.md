# Vue 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03
> 设计稿：[Vue-设计稿.html](Vue-设计稿.html)
> 依据：[设计稿基线](../README.md)、[皮肤功能清单](../../皮肤功能清单.md)、[皮肤设计规范](../../皮肤设计规范.md)、[UI 规范](../../../../NewLife.Cube.Vue/web/docs/standards/ui-spec.md)
> 视觉基线：[aurora.css](../../../../NewLife.Cube.Vue/web/core/themes/aurora.css)、[cyber.css](../../../../NewLife.Cube.Vue/web/core/themes/cyber.css)、[forest.css](../../../../NewLife.Cube.Vue/web/core/themes/forest.css)、[industrial.css](../../../../NewLife.Cube.Vue/web/core/themes/industrial.css)、[useTheme.ts](../../../../NewLife.Cube.Vue/web/core/composables/useTheme.ts)

## 1. 概述与定位

本设计稿是 NewLife 魔方官方 Vue（SPA）皮肤的九屏静态规格，用于在写页面前锁定布局、密度、控件形态与交互路径，再按《[皮肤功能清单](../../皮肤功能清单.md)》逐项实现与验收。

- **设计稿即规格**：每屏的结构、字段、状态与注释可直接映射到 `core/` 与 `apps/cube-admin/` 的真实文件；设计稿与实现冲突时先改设计稿。
- **覆盖范围**：功能清单 §3 的 60 条（P0 20 / P1 22 / P2 10 / CFG 7 / 混合 1），九屏逐条挂编号。
- **不覆盖**：Vue 2 / Element UI 2.x 的 MVC 皮肤（ElementUI、ACE 等），以及服务端 Razor 视图。
- **默认形态**：cyber 主题族 + 浅色。`useTheme.ts` 的默认族是 cyber、默认模式是 dark；本稿按交付要求默认展示浅色，工具条可切四族 × 明暗。
- **核心原则**：令牌优先（只取 `--el-*` 与中性灰）、卡片 `shadow="never"` 用边框分层、圆角 ≤12、hover 只改背景/边框、状态完整、权限可见、危险操作二次确认。

## 2. 技术栈版本与仓库现状差异

| 项 | 设计稿采用 | 仓库现状 | 差异与落地建议 |
| --- | --- | --- | --- |
| Element Plus | 2.14.9（CDN 固定） | `^2.9.7` | 同属 2.x，组件 API 兼容；落地前统一升级并回归 `--el-*` 令牌与表单/表格外观 |
| Vue | 3.5 | `^3.5.13` | 一致 |
| Tailwind | 4（等价 CSS 实现） | `^4.1.3` | 设计稿用 `grid` / `flex` 等价类；落地用 `flex`、`grid`、`gap-*`、`p-*` 语义类 |
| ECharts | 6.1.0（CDN 固定） | `^5.6.0` | 5.x 基础配置与 6.x 兼容；落地可先按 5.6 实现，再随依赖升级回归折线/柱状/环图 |
| 图标 | FontAwesome 6.7.2（静态展示） | `@element-plus/icons-vue` | 设计稿用 FA 便于静态渲染；落地统一 Element Plus 图标，菜单图标库存 EP 名 |
| 主题 | `html[data-theme]` + `html[data-mode]` | `core/themes/*.css` + `useTheme.ts` | 一致；本稿在暗色下把 `-dark-2` 反转为更亮的文本色 |
| 多语言 | 中文界面 + 标注 | `vue-i18n` + `@newlifex/cube/i18n` | 文案走词表；实体/字段/列头/枚举由后端按 `Accept-Language` 下发 |

> 设计稿的静态标记直接使用 `el-*` 类名只是为了让单文件可离线预览；实际页面必须走 Element Plus 组件与 `@newlifex/cube` 的 `resolve*` / `PageLogic`，不要复制 `el-*` 内部结构。

## 3. 设计令牌表

与设计稿 `:root` 一一对应。令牌只是 `--el-*` 的别名或派生值，不新增平行色彩体系（对齐 [ui-spec.md](../../../../NewLife.Cube.Vue/web/docs/standards/ui-spec.md)）。

| 类别 | 令牌 | 值 | 用途 |
| --- | --- | --- | --- |
| 字体 | `--font-sans` | `"PingFang SC", "Microsoft YaHei", system-ui, …` | 全站正文 |
| 字体 | `--font-mono` | `ui-monospace, Consolas, …` | IP、Json、traceId、密钥 |
| 字号 | `--fs-page-title` | 20px | 页面标题 |
| 字号 | `--fs-card-title` | 16px | 卡片标题 |
| 字号 | `--fs-body` | 14px | 正文 |
| 字号 | `--fs-caption` | 12px | 辅助说明、字段错误 |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32px | 4px 阶梯 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | 4 / 8 / 12px | 标签 / 卡片与控件 / 弹层 |
| 阴影 | `--shadow-card` | `none` | 卡片用边框分层 |
| 阴影 | `--shadow-pop` | `0 8px 24px rgba(15,23,42,.12)` | 下拉、抽屉、对话框 |
| 主色文字 | `--on-primary` | `#1d2129`（中性深灰） | 主色填充上的文字，保证 cyber/forest 浅色主题可读 |
| 主色 | `--el-color-primary` | 四主题族：`#a855f7` / `#4ade80` / `#22c55e` / `#f97316` | 主操作、选中态、链接 |
| 语义色 | `--el-color-success` / `warning` / `danger` / `info` | 随主题族 | 只表达对应语义 |
| 派生色 | `--el-color-*-light-3` ~ `light-9` | `color-mix` 与背景混合 30% → 90% | 浅底、hover、选中背景 |
| 派生色 | `--el-color-*-dark-2` | 与黑色混合 20% | 浅色模式下的文本/图标；暗色模式反转为更亮 |
| 中性色 | `--el-bg-color-page` | `#f5f6f8` / 暗色 `#0f1116` | 页面背景 |
| 中性色 | `--el-bg-color` / `overlay` | `#ffffff` / 暗色 `#181b22` / `#1e222b` | 卡片 / 弹层 |
| 中性色 | `--el-fill-color` / `light` / `lighter` / `blank` | 浅灰阶 | 表头、hover、只读框、输入底 |
| 中性色 | `--el-border-color` / `light` / `lighter` | 浅灰阶 | 表头分隔、卡片边框、行线 |
| 文字 | `--el-text-color-primary` / `regular` / `secondary` / `placeholder` | 深 → 浅 | 主文 / 次文 / 辅助 / 提示 |
| 演示条 | `--demo-*` | 中性深色 | **仅设计稿工具条，不进入产品** |

**颜色红线**：品牌十六进制只出现在 `html[data-theme]` 块中；其余颜色一律 `--el-*` 或中性灰。设计稿里 `#6366F1`、`#f59e0b` 等少量十六进制是“用户选择的颜色字段值”，不是设计令牌。`--on-primary` 是中性深灰，用于解决 cyber/forest 浅色主题下白字对比度不足。

## 4. 九屏说明

### 4.1 登录与账号（`#screen-login`）

- **布局**：左侧品牌区（Logo、价值点、版本与版权）+ 右侧登录卡；下方 3×2 分支卡（注册、MFA、找回、激活、OAuth 回跳、退出与语言）。
- **交互**：密码 / 短信 / 邮箱三个 Tab 按 `LoginConfig.login.*` 渲染；图形验证码按 `login.captcha` 显示；错误与限流就地 `el-alert`；OAuth 图标按 `oauth[]` 显示；SSO 入口常驻。
- **CFG 分支**：MFA 六位码（`code=-7` + `mfaToken`）、找回两步、激活码与重发倒计时、OAuth 预填注册（`category=oauth`）、退出确认。
- **编号**：A-01 ~ A-08、J-01。
- **接口**：`GET /Auth/LoginConfig`、`GET /Auth/Challenge`、`POST /Auth/Login`、`POST /Auth/Register`、`POST /Mfa/Verify`。
- **要点**：密码只做 Challenge-Response 加密；错误码 `-3` 与限流提示清楚；语言切换同步 `html lang/dir` 与 `Accept-Language`。

### 4.2 壳层与导航（`#screen-shell`）

- **布局**：Navbar 56px + Sider 240px（折叠 64px）+ Tabs 34px + 内容区；内容区演示面包屑与用户表格。
- **交互**：侧栏三态（展开 / 折叠 / 抽屉）由“演示态”按钮切换；菜单搜索在侧栏顶部，支持名称、拼音全拼、首字母；多标签右键菜单含刷新、关闭、关闭其他、关闭全部；首页标签不可关。
- **用户区**：头像、昵称、工作台、个人中心、安全中心、退出登录；租户切换器按 `enableTenant` 显示；语言切换；通知铃铛未读数。
- **SPA 专属**：标签状态写 `sessionStorage`（`cube-tabs`）；菜单图标存 Element Plus 名并由皮肤映射；面包屑跟随路由。
- **编号**：B-01 ~ B-09、J-02。
- **接口**：`GET /Cube/MenuTree`、`GET /Auth/Info`、`POST /Auth/SwitchTenant`、`GET /Notify/Count`。
- **响应式**：≤992px 侧栏收为抽屉，顶部菜单搜索隐藏，菜单项单列；≤640px 隐藏品牌文字与租户。

### 4.3 列表页（`#screen-list`）

- **布局**：页面头（面包屑 + 标题 + 权限位说明）→ 工具栏 → 批量条 → 查询区（两行，可收起更多条件）→ 表格 → 统计行 → 分页；下方依次是右侧列格式化示例、工具栏浮层演示、图表视图、空/加载/错误三态、危险操作确认。
- **工具栏**：新增、导入、导出（Excel/Csv/Json/Xml/Zip）、刷新、表格/图表 Segmented、列设置、高级（删除全部/备份/备份导出/恢复/清空表）；按权限显隐。
- **查询区**：关键字、布尔单选、枚举单选、枚举多选、数据源单选、数据源多选、日期区间、数值区间、地区级联、LOV、备注；条件多可收起，提供重置。
- **表格**：主表 25 列覆盖 §5.3 ItemType（含超链接列、彩色文字、行底色、布尔开关、金额/百分比/时长/IP/附件/颜色/图标/大文本/新窗口链接/操作列）；统计行与列同格式；右侧列用栅格补充展示，避免压缩列。
- **SPA 能力**：列设置抽屉（显隐、拖序、固定列、恢复默认、本地持久化）；表格/图表切换（ECharts 环图）；批量条与自定义批量入口。
- **状态**：初始空态引导新增，筛选空态引导清除；首次加载骨架屏，翻页局部 loading；接口失败保留筛选并给重试与 traceId。
- **编号**：C-01 ~ C-12、J-02、J-04。
- **接口**：`GET /api/Admin/User/meta`、`GET /api/Admin/User`、`POST /api/Admin/User/import`、`GET /api/Admin/User/export`、`GET /api/Admin/User/chart`。

### 4.4 表单与详情（`#screen-form`）

- **布局**：页面头 + 错误摘要 + 三张分组卡（基本信息 / 业务属性 / 附件与富文本）+ 底部操作栏 + 未保存确认 + 详情只读态。
- **控件**：文本、密码、大文本、布尔开关、数字、日期、枚举下拉、多选、树选择、LOV、地区级联、时长、图片上传、文件上传、富文本、Markdown、Json、颜色、图标、数据源、MFA 状态。
- **交互**：必填星号、字段说明 tooltip、`fieldErrors` 就地红字、密码强度、保存反馈、未保存离开确认；自动维护字段不显示；详情只读用纯文本/只读渲染。
- **编号**：D-01 ~ D-06、J-02、J-04。
- **接口**：`GET /api/Admin/User/meta`、`GET /api/Admin/User/{id}`、`POST /api/Admin/User`、`PUT /api/Admin/User/{id}`、`/Cube/Image`、`/Cube/File`。

### 4.5 工作台（`#screen-workbench`）

- **布局**：欢迎横幅 → 4 张 KPI → 布局编辑条 → 12 栅格卡片（监控曲线、快捷入口、登录趋势、最近登录、个人信息、系统信息、待办、AI 诊断）。
- **交互**：卡片拖动排序、隐藏/恢复、保存/重置布局（按用户持久化）；监控卡每 5 秒轮询；AI 诊断仅管理员可见，SSE 流式输出。
- **编号**：E-01、E-02、E-03、J-02。
- **接口**：`GET /api/Admin/Index/Dashboard`、`GET /api/Admin/Index/MonitorData`、`GET/POST /api/Admin/Index/GetWidgetLayout`、`SaveWidgetLayout`、`ResetWidgetLayout`、`GET /api/Admin/Index/AiDiagnose`。

### 4.6 通知（`#screen-notify`）

- **布局**：铃铛卡 + SSE 状态卡 → 消息中心（分类 + 筛选 + 列表 + 分页）→ 消息详情 + 通知偏好。
- **交互**：未读角标、最近消息、查看全部；分类/已读/时间/关键字筛选；标记已读、全部已读、处理、删除；偏好按分类选站内/邮件/短信/推送；SSE 断线降级为 `/Notify/Count` 轮询。
- **编号**：F-01 ~ F-03、J-02。
- **接口**：`GET /Notify/Count`、`Recent`、`List`，`POST /Notify/Read`、`ReadAll`、`Handle`、`Delete`，`GET/POST /Notify/Preferences`、`SavePreferences`，`POST /Notify/StreamTicket` + `/Notify/Stream`。

### 4.7 个人中心与安全（`#screen-account`）

- **布局**：左侧资料卡 + 语言与外观；右侧编辑资料、安全中心、修改密码；下方 MFA 绑定与登录日志；底部危险操作。
- **交互**：资料保存；改密；绑定/换绑手机与邮箱；第三方绑定/解绑；MFA 开启/关闭/重新绑定与备用码；关闭账号二次确认；语言/时区/主题偏好。
- **编号**：G-01 ~ G-03、J-01。
- **接口**：`GET /Auth/Profile`、`POST /Auth/UpdateProfile`、`ChangePassword`、`VerifyContact`、`Binds`、`Unbind`、`MfaSetup`、`MfaActivate`、`MfaDisable`、`CloseAccount`。

### 4.8 系统管理（`#screen-admin`）

- **布局**：角色权限树（角色列表 + 菜单树 + 6 个权限位复选）→ 用户角色分配（主角色 + 角色组）→ 设置中心（9 个 Tab，5 个单对象 + 4 个列表型）→ 文件管理（树 + 列表 + 上传）→ 无 meta 降级说明。
- **交互**：父级半选联动；保存权限串 `资源ID#权限位`；主角色与角色组保存后刷新菜单；设置页每个 Tab 独立路由；文件上传/下载/压缩/解压/复制/移动/删除；无 meta 显示说明页而非空白。
- **编号**：H-01 ~ H-07。
- **接口**：`GET /api/Admin/Role/PermissionTree`、`POST /api/Admin/Role/SavePermission`、`PUT /api/Admin/User/{id}`、`GET/PUT /api/Admin/{Core|Sys|Star|XCode|Cube|SmsConfig|MailConfig|OAuthConfig|AccessRule}`、`/api/Admin/File/*`。

### 4.9 状态页（`#screen-status`）

- **布局**：六张状态卡（403 / 404 / 401 / 429 / 加载 / 500）+ 异常与安全约定。
- **交互**：403 说明缺失权限位并可申请；404 返回上一页/工作台；401 清理令牌、保留回跳地址并跳登录；429 按 `Retry-After` 倒计时；500 展示 traceId 并可重试；加载页 5 秒后提示较慢。
- **编号**：B-08、J-02、J-03。
- **原则**：不白屏、不 404；令牌只走 `Authorization`；SSE 用一次性 ticket；失败保留用户输入与筛选条件。

## 5. 落地映射

| 设计稿区域 | 真实路径 | 说明 |
| --- | --- | --- |
| 壳层与导航 | [core/layouts/MainLayout/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/MainLayout/index.vue) | 左右布局、折叠、内容区 |
| 顶部导航 | [MainLayout/Navbar/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/MainLayout/Navbar/index.vue) | 用户区、通知、语言、租户 |
| 侧栏 | [MainLayout/Sider/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/MainLayout/Sider/index.vue) | 菜单、子菜单、折叠 |
| 面包屑 | [MainLayout/Breadcrumb/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/MainLayout/Breadcrumb/index.vue) | 路由层级 |
| 内容容器 | [MainLayout/Content/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/MainLayout/Content/index.vue) | 页面 padding 与滚动 |
| 顶层壳 | [core/layouts/RootLayout.vue](../../../../NewLife.Cube.Vue/web/core/layouts/RootLayout.vue) | 布局选择与标签 |
| 多标签 | [core/components/TabsView.vue](../../../../NewLife.Cube.Vue/web/core/components/TabsView.vue)、[core/stores/tabs.ts](../../../../NewLife.Cube.Vue/web/core/stores/tabs.ts) | 首页不可关、右键菜单、`cube-tabs` 恢复 |
| 顶栏布局族 | [core/layouts/TopMenu/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/TopMenu/index.vue)、[CyberLayout/index.vue](../../../../NewLife.Cube.Vue/web/core/layouts/CyberLayout/index.vue) | 其它布局形态 |
| 登录 | [core/pages/LoginPage.vue](../../../../NewLife.Cube.Vue/web/core/pages/LoginPage.vue)、[LoginForm.vue](../../../../NewLife.Cube.Vue/web/core/pages/LoginForm.vue) | 能力开关、Challenge、MFA |
| 注册/找回/激活 | [RegisterForm.vue](../../../../NewLife.Cube.Vue/web/core/pages/RegisterForm.vue)、[ForgotPasswordPage.vue](../../../../NewLife.Cube.Vue/web/core/pages/ForgotPasswordPage.vue)、[ActivatePage.vue](../../../../NewLife.Cube.Vue/web/core/pages/ActivatePage.vue) | A-02 ~ A-04 |
| 工作台 | [core/pages/PageHome.vue](../../../../NewLife.Cube.Vue/web/core/pages/PageHome.vue)、[workbench/WorkbenchMonitor.vue](../../../../NewLife.Cube.Vue/web/core/pages/workbench/WorkbenchMonitor.vue)、[useWorkbench.ts](../../../../NewLife.Cube.Vue/web/core/composables/useWorkbench.ts) | KPI、监控、布局 |
| 通用列表/表单 | [core/views/index.vue](../../../../NewLife.Cube.Vue/web/core/views/index.vue)、[form.vue](../../../../NewLife.Cube.Vue/web/core/views/form.vue)、[object.vue](../../../../NewLife.Cube.Vue/web/core/views/object.vue) | `/meta` 驱动 |
| 列表部件 | [ListToolbar.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListToolbar.vue)、[ListSearchBar.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListSearchBar.vue)、[ListTableContent.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListTableContent.vue)、[ListPagination.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListPagination.vue) | 工具栏、查询、表格、分页 |
| 图表 | [ListChartButton.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListChartButton.vue)、[ListChartDialog.vue](../../../../NewLife.Cube.Vue/web/core/views/components/ListChartDialog.vue) | 表格 / 图表切换 |
| 表单部件 | [FormContent.vue](../../../../NewLife.Cube.Vue/web/core/views/components/FormContent.vue)、[FormActions.vue](../../../../NewLife.Cube.Vue/web/core/views/components/FormActions.vue)、[FormPageHeader.vue](../../../../NewLife.Cube.Vue/web/core/views/components/FormPageHeader.vue) | 分组、校验、操作栏 |
| 通知 | [core/pages/NotificationPage.vue](../../../../NewLife.Cube.Vue/web/core/pages/NotificationPage.vue)、[core/stores/notification.ts](../../../../NewLife.Cube.Vue/web/core/stores/notification.ts) | 铃铛、列表、SSE、偏好 |
| 个人中心/安全 | [PageProfile.vue](../../../../NewLife.Cube.Vue/web/core/pages/PageProfile.vue)、[ProfileSecurity.vue](../../../../NewLife.Cube.Vue/web/core/pages/ProfileSecurity.vue) | 资料、改密、绑定、MFA |
| 状态页 | [PageUnauthorized.vue](../../../../NewLife.Cube.Vue/web/core/pages/PageUnauthorized.vue)、[PageNotFound.vue](../../../../NewLife.Cube.Vue/web/core/pages/PageNotFound.vue)、[Loading.vue](../../../../NewLife.Cube.Vue/web/core/pages/Loading.vue) | 403 / 404 / 加载 |
| 角色权限 | [admin/role/index.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/role/index.vue)、[RolePermissionDialog.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/role/components/RolePermissionDialog.vue) | 权限树与保存 |
| 用户角色 | [admin/user/index.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/user/index.vue)、[UserRoleDialog.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/user/components/UserRoleDialog.vue) | 主角色 + 角色组 |
| 设置中心 | [settings/SettingsTabs.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/settings/SettingsTabs.vue)、[useSettingsPage.ts](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/settings/useSettingsPage.ts) | 5 单对象 + 4 列表型 |
| 文件管理 | [admin/file/index.vue](../../../../NewLife.Cube.Vue/web/apps/cube-admin/src/views/admin/file/index.vue) | 树 + 列表 + 上传 |
| AI 助手 | [core/components/ai/AiAssistant.vue](../../../../NewLife.Cube.Vue/web/core/components/ai/AiAssistant.vue) | 悬浮入口、SSE |
| 主题 | [core/themes/aurora.css](../../../../NewLife.Cube.Vue/web/core/themes/aurora.css) 等四个文件、[useTheme.ts](../../../../NewLife.Cube.Vue/web/core/composables/useTheme.ts) | 四族 × 明暗 |
| UI 规范 | [docs/standards/ui-spec.md](../../../../NewLife.Cube.Vue/web/docs/standards/ui-spec.md) | 页面类型、卡片、状态、圆角、hover |

**共享包复用**：`resolveListControl` / `resolveControl` / `resolveSearchControl` 负责 ItemType；`PageLogic` 负责列表编排；`getExportUrl` / `importFile` 负责导出导入；`createWorkbenchLoader` / `buildWorkbenchView` / `moveWidget` 负责工作台；`openTab` / `closeOtherTabs` / `closeAllTabs` 负责多标签；`buildOAuthUrl`、`getOAuthPendingInfo`、`switchTenant` 等按需调用。皮肤不重复实现这些能力。

## 6. 迁移与风险

### 6.1 不在本文件范围

- Vue 2 + Element UI 2.x 的 MVC 皮肤（ElementUI、ACE、AdminLTE 等）不适用本设计稿；它们继续按《[皮肤设计规范](../../皮肤设计规范.md)》的【全皮肤】条款维护。
- 服务端 Razor 视图、MVC 主题切换、旧端点（`Detail?id=`、主键在 body 的 `PUT`、`DeleteSelect` 等）不再兼容。

### 6.2 CFG 缺口（开关启用后等同 P0）

| 能力 | 缺口 | 设计稿位置 | 落地要点 |
| --- | --- | --- | --- |
| MFA 登录 | 登录返回 `code=-7` 后需独立步骤与备用码入口；共享包有 `MfaLoginLogic`，皮肤需渲染 | 登录屏 MFA 卡 | 六位码、信任设备、错误不泄露；`security.mfaAvailable` 控制 |
| MFA 管理 | 开启/关闭/重绑/备用码需单独页面或安全中心区块 | 安全屏 MFA 卡 | `mfaSetup` → 扫码 → `mfaActivate`；关闭需密码 + 动态码 |
| OAuth 回跳 | 回跳后未绑定账号需预填注册（`category=oauth`） | 登录屏 OAuth 卡 | `getOAuthPendingInfo`、`buildOAuthUrl`；`state` 校验 |
| 租户 | 切换后菜单与数据需整体刷新；系统管理后台入口仅管理员 | 壳层租户下拉 | `Auth/Info.enableTenant`、`tenants[]`、`Auth/SwitchTenant` |
| 找回/激活 | 两步重置、链接激活与验证码激活、重发倒计时 | 登录屏分支卡 | `register.*` / `login.*` 开关驱动 |
| 设置中心 | 5 个单对象 + 4 个列表型，保存走 `PUT apiPrefix`（共享包无专用方法） | 系统管理屏 | 每个 Tab 独立路由，`/meta` 标题兜底 |

### 6.3 设计与实现风险

1. **Element Plus 版本差**：设计稿按 2.14.9 的组件外观绘制，仓库为 `^2.9.7`。升级前先回归 `el-form` 标签位置、`el-table` 行高与 `el-tag` 令牌；本稿的 `el-form-item` 强制 `display:block`，落地用 `label-position="top"` 等价实现。
2. **ECharts 6 与 5.6**：本稿只用折线/柱状/环图的基础配置；落地按 5.6 写也能运行，升级 6.x 后回归 `resize`、`dispose` 与主题色读取。
3. **主色对比度**：cyber `#4ade80`、forest `#22c55e` 作填充时白字对比不足，本稿用 `--on-primary`（中性深灰）承载主色按钮文字，并在暗色下把 `-dark-2` 反转为更亮文本色。落地必须保留这两条，否则菜单/标签/链接在浅色主题下不可读。
4. **2K/4K 留白**：按 [ui-spec.md](../../../../NewLife.Cube.Vue/web/docs/standards/ui-spec.md) 的页面类型宽度，列表 1200、详情/设置 800、工作台 1440；壳层全宽。2K 下内容居中、留白较大但不拉伸、不畸形；如需更大密度，先补 ADR 再调整，不在皮肤内私自放大。
5. **表格横向滚动**：25 列在 1200 宽度下必然横向滚动，这是规范允许的策略；不要为了“全部可见”压缩列宽。右侧列另用栅格示例展示，便于评审 ItemType。
6. **XSS 与上传**：富文本/Markdown 只读渲染前必须清理；上传按类型与大小限制提示；文件下载不暴露无权限地址。
7. **无 meta 降级**：接口型控制器没有 `/meta`，必须走说明页（H-07），不要白屏或 404。
8. **静态展开的演示元素**：下拉、抽屉、确认框在稿中默认展开或提供演示卡，仅为评审；实现时按注释的触发条件收起，并保留键盘焦点与 `aria-*`。

## 7. 验收清单（对应功能清单 §7）

### 7.1 P0（20 条）与混合 J-05（1 条）

- [x] A-01 登录页与能力开关 —— `#screen-login`
- [x] A-02 注册页 —— `#screen-login`
- [x] A-08 退出登录 —— `#screen-login`、`#screen-shell`
- [x] B-01 布局与多级菜单 —— `#screen-shell`
- [x] B-02 菜单权限/图标/高亮/面包屑 —— `#screen-shell`
- [x] B-03 用户信息区 —— `#screen-shell`
- [x] B-08 403/404/加载页 —— `#screen-status`
- [x] C-01 列表页框架 —— `#screen-list`
- [x] C-02 搜索区（含 dataSource 优先级）—— `#screen-list`
- [x] C-03 表格 ItemType/超链接 —— `#screen-list`
- [x] C-05 工具栏 —— `#screen-list`
- [x] C-06 导出多格式 —— `#screen-list`
- [x] C-07 导入自动识别（含 Zip）—— `#screen-list`
- [x] C-08 删除选中/删除全部 —— `#screen-list`
- [x] C-10 操作列/批量条/自定义批量 —— `#screen-list`
- [x] D-01 表单/详情框架 —— `#screen-form`
- [x] D-02 基础控件 —— `#screen-form`
- [x] D-04 校验/只读/说明/保存反馈 —— `#screen-form`
- [x] D-06 单对象配置页 —— `#screen-admin`
- [x] J-03 401/403/429 与令牌安全 —— `#screen-status`
- [x] J-05 UI/UX 设计先行 —— 本设计稿 + 本文

### 7.2 P1（22 条）

- [x] B-05 多标签 —— `#screen-shell`
- [x] B-06 菜单搜索/快捷入口 —— `#screen-shell`
- [x] B-07 主题/布局/语言切换 —— `#screen-shell`、`#screen-account`
- [x] B-09 响应式基础 —— 1440 / 2560 / 390 三档
- [x] C-04 列设置 —— `#screen-list`
- [x] C-11 统计行 ItemType —— `#screen-list`
- [x] D-03 完整 ItemType 表单 —— `#screen-form`
- [x] D-05 附件上传/预览/下载 —— `#screen-form`
- [x] E-01 工作台渲染 —— `#screen-workbench`
- [x] E-02 卡片布局 —— `#screen-workbench`
- [x] F-01 通知铃铛 —— `#screen-notify`
- [x] F-02 消息中心/偏好 —— `#screen-notify`
- [x] G-01 个人中心 —— `#screen-account`
- [x] G-02 改密/绑定 —— `#screen-account`
- [x] H-01 通用实体页 —— `#screen-list`、`#screen-form`
- [x] H-02 角色权限树 —— `#screen-admin`
- [x] H-03 用户角色分配 —— `#screen-admin`
- [x] H-04 设置中心 —— `#screen-admin`
- [x] H-07 特殊页降级 —— `#screen-admin`
- [x] J-01 全页面多语言与元数据本地化 —— 全屏注释
- [x] J-02 体验与权限按钮 —— 全屏
- [x] J-04 XSS/上传限制 —— `#screen-list`、`#screen-form`

### 7.3 P2 / CFG（设计稿已画，落地可排期）

- P2：B-10（手机抽屉）、C-09（清空表/备份）、C-12（图表）、C-13（自定义 toolbar）、E-03（AI 诊断）、F-03（SSE）、F-04（移动设备）、H-05（文件管理）、H-06（数据库/模型/值集/作业/部件/通知发送）、I-01（AI 助手）。
- CFG：A-03 找回、A-04 激活、A-05 MFA 登录、A-06 OAuth 回跳注册、A-07 SSO、B-04 租户、G-03 MFA 管理/关闭账号。
- 验收方法仍按功能清单 §6：构建、单元测试、至少 8 条 E2E、手工冒烟；P0 未清零不得发布。

## 8. 设计稿自检记录

| 项 | 结果 |
| --- | --- |
| 屏幕 section | 9 个 `<section>` / 9 个 `</section>`，id 齐全（login/shell/list/form/workbench/notify/account/admin/status） |
| 禁用词 | 无测试假文、缩写标记与模板插值（逐项检索结果为 0） |
| 结构 | HTML 标签配对检查 0 错误；单文件 UTF-8，`lang="zh-CN"` |
| 交互 | hash 切屏与刷新恢复；四主题族 × 明暗；1440/2560/390；侧栏三态；列设置抽屉；导出/高级下拉；ECharts 三图 |
| 接口 | 只引用仓库现有端点；无虚构接口 |

> 修改设计稿后请同步本文件与《[皮肤功能清单](../../皮肤功能清单.md)》的状态；设计稿与实现不一致时先改设计稿。
