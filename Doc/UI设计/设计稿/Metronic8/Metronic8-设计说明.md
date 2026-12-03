# Metronic8 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03
> 配套设计稿：[`Metronic8-设计稿.html`](Metronic8-设计稿.html)（单文件，9 屏）
> 依据：[`../README.md`](../README.md) 的九屏结构、令牌与通用要求；[`../../皮肤功能清单.md`](../../皮肤功能清单.md) 的功能编号；[`../../皮肤设计规范.md`](../../皮肤设计规范.md) §2~§9。
> 定位：MVC 服务端渲染皮肤（第二代魔方）。**无多标签、无表格/图表视图切换、表单独立页**；SPA 专属项不列入本皮肤缺口。

---

## 1. 概述

Metronic8 皮肤采用 **Metronic 8 Demo 1（dark-sidebar）** 的视觉语言：深色侧栏 `#1e1e2d`、顶部浅色 header、主色 `#009ef7`、页面底 `#f5f8fa`、白卡片 12px 圆角、KPI 使用柔和底色的 symbol 图标块、表格无竖线且悬停浅灰。设计稿覆盖登录、壳层、列表、表单、工作台、通知、个人中心、系统管理、状态页九屏，逐屏标注《皮肤功能清单》编号与真实 Razor 视图映射。

设计稿是**规格**，不是可运行皮肤：

- 只用 Bootstrap 5.3.9 + FontAwesome 6.7.2 + ECharts 6.1.0 三个 CDN，外加一份手写主题层；
- 不引用 Metronic 商业样式与脚本，但保留 `kt_app_*` DOM 语义与 `kt-` 前缀命名，便于后续替换为真实 assets；
- 屏内注释写明端点与视图文件，后续按屏实现、按屏验收。

**预览方式**：联网后直接双击打开；或在本目录执行 `python -m http.server` 后访问 `Metronic8-设计稿.html`。

**关键取舍（自主决策，记录备查）**

| 决策 | 说明 |
|------|------|
| 不引用商业模板资产 | 设计稿用 Bootstrap + 手写 CSS 复刻 Demo 1；真实皮肤仍使用仓库内 `wwwroot/assets`（授权见 §6） |
| 短信/邮箱登录标注“按配置” | 任务书要求标注“API 版专属”，但现有 `Login.cshtml` 已实现短信/邮箱 Tab（`LoginConfig.login.sms/mail` 开关）。设计稿按事实标注“按配置”，避免把已实现能力写成缺口；MFA 与 OAuth 回跳注册仍标注“API 版专属，本项目不实现” |
| `kt_app_*` id 只出现一次 | 单文件 9 屏若每屏都输出同名 id 会产生重复 id。仅壳层屏输出真实 id，其余屏用同名 class 复刻；落地时只有一份 `_Layout.cshtml` 输出这些 id |
| 宽度示意用容器查询 | 1440/2560/390 三档要在一个浏览器窗口内演示，`.stage` 使用 `container-type: inline-size`，布局响应由 `@container` 驱动；真实皮肤用 Bootstrap 栅格 + Metronic drawer 属性 |
| 表格保留横向滚动 | ItemType 全覆盖导致列多；遵循规范“宁可横向滚动，不挤压列”，并固定右侧操作列 |

---

## 2. 技术栈与版本

### 2.1 设计稿

| 资产 | 版本 | 来源 |
|------|------|------|
| Bootstrap | 5.3.9 | jsDelivr（CSS + bundle JS） |
| FontAwesome Free | 6.7.2 | jsDelivr（all.min.css） |
| ECharts | 6.1.0 | jsDelivr（echarts.min.js） |
| 主题层 | 手写 | 设计稿内 `<style>`，颜色全部走 `:root` 令牌 |

字体栈 `Poppins, PingFang SC, Microsoft YaHei, system-ui, ...`。现有 `_Layout.cshtml` 从 Google Fonts 加载 Poppins；设计稿不加载外链字体，缺少 Poppins 时回退系统中文字体，不影响布局判断。

### 2.2 现有皮肤资产现状

`NewLife.Cube.Metronic8/wwwroot/assets` 已包含 Metronic 8 构建产物（本机实测）：

| 目录 | 内容 | 体积 |
|------|------|------|
| `css/` | `style.bundle.css` | 1.3 MB |
| `js/` | `scripts.bundle.js`、`widgets.bundle.js` 等 | 0.4 MB（共 16 个文件） |
| `plugins/global/` | `plugins.bundle.css` 711 KB、`plugins.bundle.js` 2.3 MB | 11.2 MB（含插件资源） |
| `media/` | Logo、背景图、示例图 | 2.9 MB |
| 合计 | 约 100 个文件 | **约 16 MB** |

现有 `_Layout.cshtml` 的壳层属性：`data-kt-app-layout="dark-sidebar"`、`data-kt-app-header-fixed="true"`、`data-kt-app-sidebar-fixed/hoverable/push-*`、`data-kt-app-toolbar-enabled="true"`；主题模式由内联脚本写入 `html[data-bs-theme]`，并持久化到 `localStorage`。设计稿的明暗切换对应这一机制（演示用 `[data-theme]`，落地改为 `data-bs-theme` 或 Metronic 主题类）。

### 2.3 设计一致性

- 视觉：侧栏 `#1e1e2d`、菜单文字 `#a1a5b7`、激活白字 + 主色左边条、header 白底、主色 `#009ef7`、页面底 `#f5f8fa`、卡片白底 12px 圆角；
- 组件：`symbol` 图标块、`menu`/`menu-sub` 多级菜单、`card`/`card-header`/`card-toolbar`、`badge-light-*`、`btn-light-*`、`table-row-dashed`、`nav-pills` 语义均与现有视图一致；
- 状态：列表空/加载/错误、表单校验、危险确认、未读数角标、SSO/租户开关均按真实配置驱动。

---

## 3. 设计令牌

令牌位于设计稿 `:root`，暗色在 `[data-theme="dark"]` 覆盖；落地时迁移为皮肤 CSS 变量（如 `--kt-*` 或 `--cube-*`）。

| 类别 | 令牌 | 浅色 | 暗色 | 用途 |
|------|------|------|------|------|
| 主色 | `--brand` | `#009ef7` | 同左 | 主按钮、激活菜单左边条、链接、聚焦环 |
| 主色深 | `--brand-dark` / `--brand-deep` | `#0095e8` / `#0084c9` | 同左 | hover / active |
| 主色浅底 | `--brand-light` / `--brand-soft` | `#f1faff` / `#e1f0ff` | 主色 12% / 20% | light 按钮、菜单激活、选中行 |
| 侧栏 | `--sidebar` / `--sidebar-2` | `#1e1e2d` / `#1a1a27` | `#1a1a27` / `#151521` | 侧栏与 logo 区 |
| 侧栏文字 | `--sidebar-text` / `--sidebar-text-2` | `#a1a5b7` / `#7e8299` | 同左 | 一级 / 二级菜单 |
| 页面底 | `--bg-page` | `#f5f8fa` | `#151521` | 内容区背景 |
| 卡片底 | `--bg-card` | `#ffffff` | `#1e1e2d` | 卡片、header、表格底 |
| 浅底 | `--bg-soft` | `#f9fbfd` | `#26263a` | 表头、统计行、只读块 |
| 边框 | `--border` / `--border-strong` | `#eff2f5` / `#e4e6ef` | `#2b2b40` / `#36364d` | 分隔线 / 输入框 |
| 表格悬停 | `--row-hover` | `#f9fbfd` | `rgba(255,255,255,.035)` | 行悬停（无竖线） |
| 文字 | `--text-1` / `--text-2` / `--text-3` | `#181c32` / `#5e6278` / `#a1a5b7` | `#f5f8fa` / `#b5b5c3` / `#7e8299` | 主文 / 正文 / 弱文 |
| 成功 | `--success` / `--success-soft` | `#50cd89` / `#e8fff3` | 14% 透明底 | 完成、在线、已读 |
| 警告 | `--warning` / `--warning-soft` | `#ffc700` / `#fff8dd` | 14% 透明底 | 待处理、售后、限流 |
| 危险 | `--danger` / `--danger-soft` | `#f1416c` / `#fff5f8` | 14% 透明底 | 删除、风控、错误 |
| 信息 | `--info` / `--info-soft` | `#7239ea` / `#f8f5ff` | 18% 透明底 | 系统消息、API 专属标注 |
| 字体 | `--font-sans` | Poppins + 中文系统字体 | 同左 | 全局 |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-caption` | 20 / 16 / 14 / 12 px | 同左 | 页面标题 / 卡片标题 / 正文 / 说明 |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32 px | 同左 | 全站留白 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | 4 / 8 / 12 px | 同左 | 徽标 / 控件 / 卡片（≤12px） |
| 阴影 | `--shadow-card` / `--shadow-pop` | `0 0 20px rgba(24,28,50,.03)` / `0 12px 32px rgba(24,28,50,.12)` | 卡片无阴影 / 深色浮层 | 卡片以描边为主 |

**使用约束**：语义色只表达对应语义；行底色与彩色文字必须同时有文字说明，颜色不单独承载信息；除主色外不新增装饰色。

---

## 4. 九屏说明

| # | 屏幕（锚点） | 功能编号 | 内容要点 | MVC 适配说明 |
|---|--------------|----------|----------|--------------|
| 1 | 登录与账号 `#screen-login` | A-01~A-08（A-07 仅入口）、J-01 | 左品牌 + 右登录卡；用户名/密码/图形验证码/记住我；第三方图标；语言切换；注册、找回、激活、MFA、OAuth 回跳状态卡 | Razor 独立页（`Layout=null`）；短信/邮箱 Tab 由 `LoginConfig` 开关驱动；MFA 与 OAuth 回跳注册标注 API 专属 |
| 2 | 壳层与导航 `#screen-shell` | B-01~B-09（B-05 为 SPA 专属，MVC 不适用）、J-02 | 深色侧栏多级菜单（高亮 + 父级展开 + 折叠按钮）、面包屑、菜单搜索、租户切换、通知铃铛、用户下拉、顶部刷新/全屏/语言/主题；交互示意卡 | `_Layout.cshtml` + `_Layout_Aside*` + `_Layout_Header*`；折叠用 `data-kt-toggle`，移动端用 `data-kt-drawer` |
| 3 | 列表页 `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏（新增/导入/导出/刷新/列设置/图表禁用/高级）、批量条、8 类查询控件（可折叠 + 重置）、全 ItemType 表格、统计行、分页、空/加载/错误小卡 | `List.cshtml` + `_List_*` 局部视图；图表视图切换为 SPA 专属，MVC 以 `_List_Dashboard` 图表卡展示 |
| 4 | 表单与详情 `#screen-form` | D-01~D-06、J-02 | 5 个分组卡片、三栏响应式栅格、全部字段类型（地区级联/时长/文件/图片/富文本/Markdown/Json/颜色/图标/密码/LOV/多选/树选择）、必填/说明/校验错误、未保存确认、底部 sticky 操作栏；同屏只读详情 | 独立 Razor 页（`Form`/`AddForm`/`EditForm`/`Detail`）；`_Form_Body` 按 Category 分组，`_Form_Type_*` 派发控件 |
| 5 | 工作台 `#screen-workbench` | E-01、E-02 | 欢迎横幅、4 张 KPI symbol 卡、MonitorData CPU/内存曲线（ECharts）、快捷入口、最近登录、服务器信息、个人信息、系统动态；卡片拖动/隐藏/保存/重置 | `WidgetManager` + `WidgetController` + `_Cube_Widgets_ECharts`；卡片按角色与 AdminOnly 过滤，按用户持久化布局 |
| 6 | 通知 `#screen-notify` | F-01~F-03、J-02 | 铃铛下拉（未读数/最近 3 条/查看全部）、消息中心（分类 Tab、已读/时间/关键字、标为已读/处理/删除、全部已读）、通知偏好、SSE 连接状态与轮询兜底 | 现有通知抽屉可复用；消息中心页新增；SSE 为增强，轮询（60s）兜底；移动端推送为 API 专属 |
| 7 | 个人中心与安全 `#screen-account` | G-01~G-03 | 资料头（头像/角色/在线/登录次数/上次登录/IP/注册时间）、基本资料、修改密码、绑定/换绑邮箱手机、第三方绑定/解绑、安全设置、关闭账号危险区 | `User/Info`、`User/ChangePassword`、`User/Binds`；MFA 管理不实现（后端 `MfaController` 已具备） |
| 8 | 系统管理 `#screen-admin` | H-01~H-07 | 角色权限树（菜单 + 6 个权限位、父子级联）、用户角色分配（主角色 + 角色组 + 数据范围）、设置中心 Tabs、文件管理、特殊页入口、无 `/meta` 降级 | `Role/_Form_SetPermission`、`User/_Form_Dashboard`、`_Object_Config_Nav`、`File/Index`、`Index_Metronic8/*` |
| 9 | 状态页 `#screen-status` | B-08、J-02、J-03 | 403/404/500 三卡 + 加载骨架 + 401 跳转 + 429 限流提示；返回工作台/上一页/重试出口 | 框架异常与限流中间件输出；错误页保留壳层与出口，不白屏 |

**ItemType 覆盖核对（列表 / 表单）**

| 类型 | 列表屏 | 表单屏 |
|------|--------|--------|
| 主键/只读 | 订单号（链接） | 订单号只读 |
| 布尔 | 是否开票 ✓/✗ | 是否加急/开票开关 |
| 枚举 | 订单状态徽标 | 订单状态下拉 |
| 多选 | 支付方式标签 | 关联标签 |
| Map/数据源 | 客户（可点链接） | 客户 LOV、业务员 |
| 日期时间 | 下单时间（完整） | datetime-local + 时长 |
| 数值/金额 | 订单金额、优惠率 | 金额、优惠率、运费 |
| 百分比 | 优惠率 | 优惠率（8.5 ≠ 0.085 提示） |
| 时长 | 处理时长 `01:12:35` | 时/分/秒三段输入 |
| 图片/文件 | 商品图缩略、合同.pdf | 图片上传、附件行 |
| 大文本 | 备注省略 + title | 详细地址 Textarea |
| 富文本/Markdown | Json 折叠徽标 | 富文本工具栏、Markdown 编辑/预览 |
| Json | 扩展数据徽标 | Json 编辑器 |
| 颜色/图标 | 详情色块 | 颜色选择、图标选择 |
| 地区级联 | 收货地区路径 | 省/市/区三下拉 |
| LOV/树选择 | 客户等级 | LOV 选择、父级订单树 |

---

## 5. 落地映射

### 5.1 视图文件 → 设计模块

| 设计模块 | 真实文件 | 说明 |
|----------|----------|------|
| 壳层 / 侧栏 / 顶部 | `Views/Metronic8/_Layout.cshtml`、`_Layout_Aside.cshtml`、`_Layout_Aside_Menu.cshtml`、`_Layout_Aside_MenuItem*.cshtml`、`_Layout_Header.cshtml`、`_Layout_Header_Breadcrumb.cshtml`、`_Layout_Header_Navbar*.cshtml` | 保留 `kt_app_*` id 与 `data-kt-*` 属性；`_Layout_Header_Menu` 为顶部 mega menu，可按设计收敛到搜索/快捷入口 |
| 列表页 | `List.cshtml`、`_List_Toolbar.cshtml`、`_List_Toolbar_Batch.cshtml`、`_List_Toolbar_Adv.cshtml`、`_List_Data.cshtml`、`_List_Data_Item.cshtml`、`_List_Data_Action.cshtml`、`_List_Data_Stat.cshtml`、`_List_Pager.cshtml`、`_List_Dashboard.cshtml` | 工具栏高级菜单含 Excel/Csv/Xml/Json、删除选中/全部、备份/还原；图表卡在表格上方 |
| 表单 / 详情 | `Form.cshtml`、`AddForm.cshtml`、`EditForm.cshtml`、`Detail.cshtml`、`_Form_Header.cshtml`、`_Form_Body.cshtml`、`_Form_Editor.cshtml`、`_Form_Editor_Item.cshtml`、`_Form_Type_*.cshtml`、`_Form_Footer.cshtml` | `_Form_Body` 已按 Category 分组；`_Form_Type_File/ListBox/Map` 对应附件、多选、数据源 |
| 登录 | `Areas/Admin/Views/User_Metronic8/Login.cshtml`、`Login_OAuth.cshtml` | 密码 + 短信/邮箱（按配置）+ 注册 + 找回 + 图形验证码 + OAuth 按钮；`Layout=null` |
| 工作台 | `Areas/Admin/Views/Index_Metronic8/Main.cshtml`、`_List_Dashboard.cshtml`、`Views/Metronic8/_Cube_Widgets_ECharts.cshtml`、`WidgetManager` / `WidgetController` | KPI/图表/列表/Kv 卡；图表轮询后追加数据点并 resize |
| 通知 | `_Layout_Header_Navbar_Notification.cshtml`、`_Layout_Drawer_Notifycation*.cshtml`（现有抽屉） | 新增消息中心页复用设计稿列表结构；偏好与 SSE 按需接入 |
| 个人中心 | `User_Metronic8/Info.cshtml`、`ChangePassword.cshtml`、`Binds.cshtml`、`_Layout_Toolbar.cshtml` | 资料、改密、第三方绑定；安全设置按配置显示 |
| 系统管理 | `Role_Metronic8/_Form_SetPermission.cshtml`、`User_Metronic8/_Form_Dashboard.cshtml`、`_Object_Config_Nav.cshtml`、`File_Metronic8/Index.cshtml`、`Index_Metronic8/Assembly.cshtml`、`Cache.cshtml`、`ServerVar.cshtml`、`Session.cshtml`、`ProcessModules.cshtml` | 权限树、角色分配、设置中心、文件管理、服务器/缓存/会话特殊页 |
| 状态页 | 框架异常处理中间件 + 登录/限流中间件 | 403/404/500/401/429；错误页保留返回出口 |

### 5.2 DOM 与类名映射

| 设计稿 | 实现建议 |
|--------|----------|
| `#kt_app_body` / `data-kt-app-layout="dark-sidebar"` | 沿用 `_Layout.cshtml` body 属性，不新增并行根节点 |
| `#kt_app_page` / `#kt_app_wrapper` / `#kt_app_sidebar` / `#kt_app_header` / `#kt_app_main` / `#kt_app_content` / `#kt_app_content_container` | 现有层级已存在；设计稿仅壳层屏保留唯一 id，其余屏为示意 |
| `.menu` / `.menu-item` / `.menu-link` / `.menu-sub` | 复用 Metronic menu 结构；当前 `_Layout_Aside_MenuItem` 的 `menu-accordion` 可改为 `menu-item open` 或继续用 `data-kt-menu-trigger` |
| `.symbol` / `.symbol-label` | KPI 图标块；用 `symbol-primary/success/warning/danger` 对应蓝/绿/橙/红 |
| `.card` / `.card-header` / `.card-title` / `.card-toolbar` / `.card-body` | 现有 `card card-flush`、`card-body` 结构一致；`card` 需保持 block 布局，避免 Bootstrap `card-body flex:1` 在等高栅格中把内容推到底部 |
| `.table.kt-table`（无竖线 + 虚线行） | 落为 `table table-hover table-row-bordered table-row-dashed align-middle`；操作列用 `position: sticky; right: 0` |
| `.seg-radio` | 枚举/布尔单选；MVC 可用 `btn-check` + `btn-outline` 或 radio 组 |
| `.btn-light-*` / `.badge-light-*` | 对应 Metronic 的 `btn-light-primary`、`badge-light-success` 等；语义色不混用 |
| `.spec-bar` / `.design-bar` | 仅设计稿存在，落地删除 |

### 5.3 交互落地要点

1. **暗色主题**：沿用 `html[data-bs-theme]` + `localStorage`；设计稿的 `[data-theme]` 仅演示。切换后需同步 ECharts 轴/图例颜色（重新 `setOption` 或 dispose 重建）。
2. **侧栏折叠**：真实皮肤用 Metronic `data-kt-toggle`（`app-sidebar-minimize`）与 `data-kt-drawer`（移动端），不要用设计稿的 `sidebar-collapsed` class 直接替代；折叠宽度 72px、图标居中、hover 出 tooltip。
3. **菜单搜索（B-06，当前缺口）**：现有侧栏无搜索框。落地时在 header 增加输入框，数据来自后端菜单树的 `Name` / `pinYin` / `initials`；当前 `IMenu` 若无拼音字段，需在菜单接口补充或前端用 `Menu.Name` 兜底，**不得前端自造权限**。
4. **表格**：列宽按类型给最小值（日期 80/134，数字 ≥80，时间 ≥140）；表格容器 `overflow-x:auto`；操作列 sticky。
5. **表单**：`_Form_Body` 的分组已存在，按 `Category` 渲染；大文本/HTML/Markdown 全宽；`fieldErrors` 按字段名定位（camelCase/PascalCase 不敏感）。
6. **危险操作**：统一 `confirm` Modal（设计稿 `#confirmModal`），按触发按钮覆写标题与说明，必须勾选“已了解后果”后确认按钮可用（落地时加 disabled 逻辑）。
7. **2K/4K**：≥1600px 且选择 2560 示意时，内容区限宽 2200px 居中、查询区 6 列、表单 4 列，避免大屏留白过多；4K 同理按比例扩展。
7. **图表**：`_Cube_Widgets_ECharts` 已有 `resize` 监听；工作台轮询 `MonitorData` 追加点需限制窗口长度（如 60 点）避免内存增长。

---

## 6. 迁移与风险

| 风险 | 影响 | 应对 |
|------|------|------|
| **Metronic 商业授权** | 仓库内 `wwwroot/assets` 为商业模板产物，再分发/多项目复用可能超出授权 | 保留现有授权凭证；不在设计稿或文档中复制模板源码；对外分发前确认许可范围；若授权不可覆盖，改用开源替代主题 |
| **assets 体量 16 MB** | 首屏 CSS/JS 达数 MB，弱网加载慢 | 启用 gzip/brotli、静态资源缓存与 CDN；按页面拆分 bundle；`plugins.bundle` 只保留实际使用的插件；图片压缩/WebP |
| **jQuery 插件** | `plugins.bundle.js` 含 jQuery、daterangepicker、multiselect、bootstrap-select 等；与 Bootstrap 5 原生组件并存 | 新页面优先用 Bootstrap 5 原生控件（date input、dropdown、modal）；旧插件仅维持现有视图；逐步替换 `form_datetime`、`multiselect` 初始化 |
| **主题初始化** | 现有 `_Layout` 内联脚本设置 `data-bs-theme`，与 Metronic `KTThemeMode` 双写可能冲突 | 统一入口：只保留 `KTThemeMode` 或只保留内联脚本；`localStorage` key 与 `data-bs-theme` 一致；SSR 首屏避免闪烁 |
| **Bootstrap 版本差异** | Metronic 8 自带 Bootstrap 5.1/5.2 构建，设计稿用 5.3.9 | 设计稿只用 5.3 中与 5.1 兼容的组件；`form-select`、`dropdown`、`modal` 行为一致；升级时做回归 |
| **重复 id / 多屏样式泄漏** | 设计稿若多屏输出 `kt_app_*` 会产生重复 id；主题 class 可能互相影响 | 落地只有一份 `_Layout`；设计稿仅壳层屏保留 id；CSS 作用域用 `.app-*`/`.kt-*` 前缀 |
| **字体** | Poppins 从 Google Fonts 加载，国内网络可能失败 | 自托管字体或使用系统中文字体栈；`font-display: swap` |
| **菜单搜索数据** | 后端菜单若未下发拼音，搜索只能按名称匹配 | 先在名称/URL 上实现；拼音作为增强，接口补齐后再启用全拼/首字母 |
| **SSE / 轮询** | 通知实时性依赖连接，弱网会退化 | 保持 60s 轮询兜底；SSE 断线指数退避；未读数与列表分离请求，避免互相阻塞 |

---

## 7. 验收清单

### 7.1 设计稿自检（本文件配套 HTML）

- [x] 9 个 `<section class="screen">`，id 分别为 `screen-login|shell|list|form|workbench|notify|account|admin|status`
- [x] 每屏 `.spec-bar` 含功能编号、标题、用途、MVC 标注
- [x] `:root` 令牌逐项注释；`[data-theme="dark"]` 覆盖；圆角 ≤12px；间距 4/8/12/16/24/32
- [x] 顶部固定工具条：9 屏按钮 + 明暗 + 1440/2560/390；切屏同步 `location.hash`
- [x] 登录：品牌区 + 登录卡 + 验证码 + 第三方 + 语言 + 注册/找回/激活/MFA/OAuth 状态卡
- [x] 壳层：深色侧栏多级菜单、高亮、折叠、面包屑、菜单搜索、租户、铃铛、用户下拉、刷新/全屏/语言/主题
- [x] 列表：工具栏、批量条、8 类查询控件、折叠/重置、全部 ItemType、超链接/彩色文字/行底色/统计行、分页、空/加载/错误
- [x] 表单：分组、响应式栅格、全部控件、必填/说明/错误、未保存确认、底部操作栏、同屏只读详情
- [x] 工作台：KPI、MonitorData 曲线（ECharts 实际渲染）、快捷入口、最近登录、服务器/个人信息、卡片拖动/隐藏/保存说明
- [x] 通知 / 账户 / 系统管理 / 状态页四屏内容完整
- [x] 真实中文数据；无 lorem、TODO、`{{}}` 占位
- [x] 图片/链接为本地锚点或真实端点注释；无虚构外链
- [x] 图标按钮带 `aria-label`/`title`；全局 `:focus-visible`
- [x] ≤992px：侧栏抽屉、表单单列、表格横滚、工具栏换行；390px 无横向溢出

### 7.2 落地验收（实现阶段）

- [ ] 九屏对应页面/局部视图按设计稿结构完成，功能编号逐项自查（《皮肤功能清单》§7）
- [ ] 菜单权限过滤、按钮权限位（0x01/0x02/0x04/0x08/0x10/0x20）与后端一致
- [ ] 列表查询控件按 `lovCode`/`dataSource` 优先判定；统计行/分页/导入导出可用
- [ ] 表单必填、`fieldErrors`、未保存确认、危险操作二次确认可用
- [ ] 工作台 KPI/图表/卡片布局保存与恢复可用；图表 resize 正确
- [ ] 通知未读数、已读/全部已读/处理/删除、偏好保存可用；SSE 断开可降级
- [ ] 个人中心改密/绑定/解绑可用；MFA/关闭账号按“不实现/后端具备”标注
- [ ] 系统管理权限树保存、角色分配、设置中心保存、文件管理可用；无 meta 页不白屏
- [ ] 明暗主题、1440/2560/390、平板/手机回归通过；无横向溢出（表格除外）
- [ ] 关键页面走查：登录 → 工作台 → 列表 → 表单 → 通知 → 个人中心 → 系统管理 → 状态页

---

## 8. 附：设计稿文件结构

```
Metronic8-设计稿.html
├─ <head>  CDN（Bootstrap / FontAwesome）+ 手写主题层
├─ .design-bar            固定工具条（9 屏 / 明暗 / 宽度）
├─ .stage
│  ├─ #screen-login       品牌区 + 登录卡 + 账号状态卡
│  ├─ #screen-shell       唯一输出 kt_app_* id 的壳层 + 交互示意
│  ├─ #screen-list        工具栏 / 批量条 / 查询 / 表格 / 分页 / 状态卡
│  ├─ #screen-form        表单分组 + 只读详情
│  ├─ #screen-workbench   KPI + ECharts + 卡片
│  ├─ #screen-notify      铃铛 / 消息中心 / 偏好 / SSE
│  ├─ #screen-account     资料 / 改密 / 绑定 / 安全 / 危险区
│  ├─ #screen-admin       权限树 / 角色 / 设置 / 文件 / 降级
│  └─ #screen-status      403 / 404 / 500 / 加载 / 401 / 429
├─ #confirmModal          危险操作确认（可覆写标题/说明）
├─ #importModal           导入（Excel/Csv/Json/Zip + 结果行）
└─ JS：切屏 hash、主题、宽度、折叠/抽屉、菜单展开、更多条件、ECharts、确认框
```
