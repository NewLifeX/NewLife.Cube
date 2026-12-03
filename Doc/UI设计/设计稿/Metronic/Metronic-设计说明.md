# Metronic 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03
>
> 配套设计稿：[Metronic-设计稿.html](Metronic-设计稿.html)
>
> 目标皮肤：`NewLife.Cube.Metronic`（MVC，当前实现目录 `Views/Metronic3`）
>
> 依据：《[魔方皮肤 HTML 设计稿基线](../README.md)》《[皮肤功能清单](../../皮肤功能清单.md)》《[皮肤设计规范](../../皮肤设计规范.md)》

---

## 1. 概述

本设计稿把 Metronic 皮肤的 MVC 页面统一到 **Metronic 8 Demo 7** 的视觉语言：浅色侧栏、顶部工具栏、紫色主色 `#7239ea`、`#f5f5f9` 页面底、白色圆角 12px 卡片、无竖线表格和柔和色 symbol。设计稿是后续改造的规格：9 屏结构、字段类型、状态与交互均按 MVC 服务端渲染能力裁剪。

**设计稿不引用 Metronic 商业模板的 CDN 或资产**。页面用 Bootstrap 5.3.9 + FontAwesome 6.7.2 + ECharts 6.1.0 搭骨架，再用自写的 `kt-` 主题层承载 Metronic 8 的语义（`kt-card`、`kt-symbol`、`kt-toolbar`、`kt-menu` 等）。正式落地时使用仓库内已授权的 Metronic 资产，不把设计稿 CDN 带进生产。

**MVC 边界**：本皮肤不实现多标签、表格/图表视图切换、表单弹窗化、SPA 客户端路由；新增/编辑/详情为独立 Razor 页；菜单由 `ManageProvider.Menu` 按权限下发；列表状态由查询字符串与服务端分页维护。

### 1.1 任务书取舍记录

| 取舍 | 设计稿做法 | 说明 |
|------|------------|------|
| 短信/邮箱验证码登录 | 标注“API 版专属，本项目不实现”，登录主卡片只展示密码登录 | 现状 `_Login_Login.cshtml` 在 `EnableSms`/`EnableMail` 为真时确实渲染验证码 Tab，属于配置驱动的已有代码。若要与现状一致，落地时可按配置保留/隐藏；设计稿按任务书默认不展示。 |
| 图形验证码 | 登录卡片保留 4 位图形验证码与刷新 | 现状 Metronic3 登录页未渲染图形验证码；API 版有 `GET /Auth/Captcha`。这是**设计先行**：落地需在 MVC 登录 Action 接入同一 `CaptchaScene` 能力，或按配置隐藏该字段。 |
| MFA | 登录状态卡、个人中心均标注“API 版专属，本项目不实现” | MVC 无 MfaController；API 版使用 `MfaController`（Setup / Activate / Disable / Status）。 |
| OAuth 回跳注册 | 登录页第三方入口保留（MVC `/Sso/Login/{name}`），回跳后的预填注册标注 API 专属 | A-06 是 API 版能力；MVC 只做已绑定账号的第三方登录。 |
| 列表列数 | 用户列表 25 列，覆盖全部 ItemType，允许横向滚动 | 目的是把规格讲全；真实业务列数由 `ListFields` 决定，列宽与横滚规则按规范 §7.5。密码不在列表展示，仅在表单覆盖。 |
| 工作台卡片能力 | 拖动、隐藏、保存、重置全部做成可交互演示 | MVC 已有 `IndexController.SaveOrder / HideWidget / ResetLayout`，可真实落地。 |
| 主题与宽度预览 | 明暗主题 + 1440/2560/390 宽度示意；390 使用容器查询重排 | 设计稿工具条用 `?theme=dark&width=390` 也可直接打开对应状态，方便评审与截图。 |

---

## 2. 技术栈与版本

| 层次 | 当前皮肤 | 本设计稿 | 备注 |
|------|----------|----------|------|
| 模板 | Metronic 7（`wwwroot/metronic`） | Metronic 8 Demo 7 视觉 | 设计稿不加载 Metronic 资产 |
| CSS 框架 | Bootstrap 4.6.0（`style.bundle.min.css` 头部可验证） | Bootstrap 5.3.9（CDN） | 生产建议使用仓库内 5.3.x 资产，不依赖公网 CDN |
| 图标 | Flaticon 字体 + LineAwesome（`la la-*`） | FontAwesome 6.7.2（`fa-solid/regular/brands`） | 需要图标映射表 |
| 图表 | 现有 `_ECharts` 局部视图 + 本地 echarts | ECharts 6.1.0（CDN） | 工作台/图表卡按需加载 |
| 交互 | jQuery + Metronic 7 `KTApp` / `KTMenu` / `KTUtil` | 原生 JS + Bootstrap 5 Data API | 设计稿不依赖 jQuery |
| 字体 | Poppins / Roboto（WebFontLoader） | 系统中文字体栈 + `Segoe UI` | 避免额外字体请求；如保留 Poppins 需自托管 |

当前实现的关键事实：

- `NewLife.Cube.Metronic/wwwroot/metronic/css/style.bundle.min.css` 顶部为 Bootstrap v4.6.0；`_Layout.cshtml` 加载 `plugins.bundle.js/css`、`scripts.bundle.min.js`，并设置 `KTAppSettings`（主题 primary 为 `#1BC5BD`）。
- 列表/表单大量依赖 jQuery 插件：`bootstrap-multiselect`、`datetimepicker`、`daterangepicker`、`bootstrap-switch`、`artDialog`、`Cube.js`。
- 菜单图标来源混合：`Menu.Icon`（常见 `fa-*`）、Flaticon（`flaticon-*`）、LineAwesome（`la-*`）。
- 仓库已有 `NewLife.Cube.Metronic8`，其 `wwwroot/assets/css/style.bundle.css` 为 Bootstrap 5.3.0 / Metronic 8（Demo 1，深色侧栏 `#009ef7`）。可作为路线 A 的资产与视图迁移参考。

### 2.1 两条落地路线

| 维度 | 路线 A：升级到 Metronic 8 Demo 7 | 路线 B：保留 Metronic 7 资产，只迁移令牌与布局 |
|------|-----------------------------------|--------------------------------------------------|
| 做法 | 复用/替换为 Metronic 8 资产（可基于现有 `NewLife.Cube.Metronic8/wwwroot/assets`），新增 Demo 7 浅色侧栏 + `#7239ea` 主题层；逐页迁移视图到 Bootstrap 5 | 保留 `wwwroot/metronic`（BS4 + Metronic 7），在 `Cube.css` 上叠加 `kt-` 令牌层，重写侧栏/头部/卡片/表格外观，保留 jQuery 插件 |
| 视觉一致度 | 高，和本设计稿 1:1 接近 | 中，颜色/圆角/阴影可对齐，但 BS4 组件与 Metronic 7 结构会限制细节 |
| 工作量 | 大：布局、菜单、列表、表单、工作台、所有局部视图 + 插件替换 | 中：主要是 CSS/布局；局部视图改动较小 |
| 风险 | 中高：BS4→BS5 属性/类名、jQuery 插件、KT JS API、图标体系 | 中：技术债继续累积；暗色与新版组件能力弱；后续再升级成本更高 |
| 暗色主题 | 原生 CSS 变量 + `data-bs-theme` 思路，成本低 | 需为每个组件补覆盖；成本高且容易漏 |
| 依赖/license | 需确认 Metronic 8 资产授权与版本；可复用仓库已有资产 | 现有授权继续有效 |
| 适合 | 计划持续维护 Metronic 皮肤、愿意做一次性的视图迁移 | 发版窗口很紧、只能先统一视觉 |

**推荐：路线 A**。理由：

1. 仓库已经存在 Metronic 8（Bootstrap 5.3）资产与一套 `Metronic8` 视图，说明升级不是从零开始；Demo 7 主要差异是主题变量与浅色侧栏，可在资产上做主题层。
2. 本设计稿的技术基线就是 Bootstrap 5.3；路线 A 不需要把设计稿的类名/属性再翻译回 BS4。
3. 暗色主题、圆角/阴影/符号体系、响应式栅格在 BS5 上都更接近 Metronic 8 的官方实现，长期维护成本最低。
4. 路线 B 虽然短期快，但以后仍要再做一次升级，且设计稿中的 12px 卡片、无竖线表格、`kt-` 语义层会在 BS4 上不断打补丁。

如果发版窗口只能容纳一次小改：先用路线 B 落令牌与壳层（只改 CSS + `_Layout`/`_Layout_Aside`），把列表/表单迁移排到下一迭代；不要在同一次发布里同时换 Bootstrap 大版本和全部业务视图。

### 2.2 推荐实施顺序

1. **令牌与主题层**：新增 `wwwroot/metronic8-demo7/`（或 `wwwroot/css/metronic-demo7.css`）承载 `:root` 变量、暗色变量和 `kt-` 组件样式；先不动业务视图。
2. **壳层**：迁移 `_Layout`、`_Layout_Aside`、`_Layout_Header`、`_Layout_LoginUser`，完成浅色侧栏、顶部工具栏、菜单搜索、通知、租户、用户区。
3. **列表页**：`List`、`_List_Toolbar`、`_List_Data`、`_List_Data_Item`、`_List_Pager`；先只做用户/角色两个实体，验证 ItemType 与横滚。
4. **表单页**：`Form`、`_Form_Item`、`_Form_Group`、`AddForm`、`EditForm`、`Detail`；替换 jQuery 日期/多选/开关插件。
5. **工作台与通知**：`Index/Main` + `_NotifyBell`；接通 `SaveOrder` / `HideWidget` / `ResetLayout` 与 60 秒轮询。
6. **个人中心与系统管理**：`User/Info`、`ChangePassword`、`Binds`、`Role/SetPermission`、配置页、`File/Index`。
7. **状态页与收尾**：`Error.cshtml`、401/403/429 分流、图标映射、暗色回归、性能与无障碍检查。

---

## 3. 设计令牌

### 3.1 亮色

| 类别 | 令牌 | 值 | 用途 |
|------|------|----|------|
| 品牌 | `--brand` | `#7239ea` | 主按钮、选中菜单、链接、图表主色 |
| 品牌 | `--brand-hover` / `--brand-active` | `#5b2bc4` / `#4a22a6` | hover / active |
| 品牌 | `--brand-soft` / `--brand-soft-2` | `#f1ecfd` / `#e5dbfb` | 选中底、软按钮、标签 |
| 语义 | `--success` | `#17c653` | 启用、成功、正向趋势 |
| 语义 | `--warning` | `#f6b100` | 待处理、警告、行底色 |
| 语义 | `--danger` | `#f1416c` | 删除、失败、危险强调 |
| 语义 | `--info` | `#3e97ff` | 信息、普通提示 |
| 中性 | `--bg-page` | `#f5f5f9` | 页面背景 |
| 中性 | `--bg-card` / `--bg-sidebar` | `#ffffff` / `#ffffff` | 卡片 / 浅色侧栏 |
| 中性 | `--bg-muted` / `--bg-hover` | `#f9f9fb` / `#f4f4f7` | 弱底 / 菜单 hover |
| 中性 | `--border` / `--border-strong` | `#f0f0f5` / `#e4e4ec` | 分割线 / 控件边框 |
| 文字 | `--text-1` / `--text-2` / `--text-3` | `#181c32` / `#5e6278` / `#a1a5b7` | 主 / 次 / 弱 |
| 表格 | `--table-head-bg` / `--table-row-hover` / `--table-line` | `#fcfcfd` / `#f9f9fb` / `#f1f1f4` | 表头 / 悬停 / 横线 |
| 字体 | `--font-sans` | `"PingFang SC", "Microsoft YaHei", "Segoe UI", system-ui, sans-serif` | 中文优先 |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-caption` | `20 / 16 / 14 / 12px` | 页面 / 卡片 / 正文 / 辅助 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | `4 / 8 / 12px` | 控件 / 卡片 / 弹层，最大 12px |
| 间距 | `--sp-1` ~ `--sp-6` | `4 / 8 / 12 / 16 / 24 / 32px` | 统一留白 |
| 阴影 | `--shadow-card` / `--shadow-pop` | `0 0 20px rgba(76,87,125,.05)` / `0 14px 40px rgba(24,28,50,.14)` | 卡片轻阴影 / 弹层 |
| 壳层 | `--sidebar-w` / `--header-h` | `264px` / `64px` | 侧栏 / 头部 |

### 3.2 暗色

| 令牌 | 值 | 说明 |
|------|----|------|
| `--bg-page` | `#151521` | 页面底 |
| `--bg-card` / `--bg-sidebar` | `#1e1e2d` | 卡片与侧栏 |
| `--bg-muted` / `--bg-hover` | `#1b1b28` / `#2a2a3c` | 输入底 / hover |
| `--border` / `--border-strong` | `#2a2a3c` / `#3a3a4d` | 分割线 / 控件边框 |
| `--text-1` / `--text-2` / `--text-3` | `#f5f5f9` / `#b5b5c3` / `#7e8299` | 主 / 次 / 弱 |
| `--brand-soft` | `rgba(114,57,234,.18)` | 选中底 |
| `--success-soft` / `--warning-soft` / `--danger-soft` / `--info-soft` | 对应主色 15% 透明 | 语义软底 |

> 实现映射：Bootstrap 5 的 `.card` / `.btn` / `.form-control` 用 `--bs-*` 变量；Metronic 8 的 `.card`、`.symbol`、`.menu`、`.btn` 语义可用 `kt-` 类名逐项对应。设计稿中的 `kt-` 是规格层，不要求生产代码保留同名类。

---

## 4. 九屏说明

| 屏 | 锚点 | 覆盖功能 | 主要设计决策 |
|----|------|----------|--------------|
| 登录与账号 | `#screen-login` | A-01/A-02/A-03/A-08、J-01 | 左品牌渐变 + 内联 SVG；右卡片密码 + 图形验证码 + 第三方；注册/找回/激活/MFA 状态卡标注 MVC 是否实现。 |
| 壳层与导航 | `#screen-shell` | B-01~B-04、B-06~B-09、J-02 | 浅色多级侧栏、菜单搜索、面包屑、通知铃铛、租户切换、用户下拉；无多标签。 |
| 列表页 | `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏 + 批量条 + 8 类查询 + 25 列全 ItemType 表格 + 统计行 + 分页 + 状态卡 + 删除确认。 |
| 表单与详情 | `#screen-form` | D-01~D-06、J-02、J-04 | 分组卡片、三栏栅格、全控件、必填/说明/错误、未保存确认、底部操作栏；同屏只读详情。 |
| 工作台 | `#screen-workbench` | E-01/E-02 | 欢迎横幅 + 4 KPI + 登录趋势 + 快捷入口 + 最近登录 / 服务器 / 待办；卡片拖动、隐藏、保存、重置。 |
| 通知 | `#screen-notify` | F-01/F-02 | 铃铛浮层、分类/状态/时间/关键字筛选、已读/处理/删除、通知偏好；60 秒轮询，不做 SSE/推送。 |
| 个人中心与安全 | `#screen-account` | G-01~G-03 | 资料、安全状态、改密、第三方绑定、MFA（API 专属）、关闭账号、登录记录。 |
| 系统管理 | `#screen-admin` | H-01~H-07 | 角色权限树、用户角色分配、9 个设置 Tab（5 单对象 + 4 列表型）、文件管理、无专用视图降级。 |
| 状态页 | `#screen-status` | B-08、J-02、J-03 | 403/404/500/401/429、加载/空态、Toast、强确认短语；错误页保留返回入口。 |

### 4.1 登录与账号

- 密码登录 + 图形验证码 + 记住用户名 + RSA-OAEP Challenge 提示；失败/限流提示在表单顶部。
- 注册（`AllowRegister`）与找回密码是 MVC 已实现；激活账号、MFA 标注 API 版专属；短信/邮箱验证码登录与 OAuth 回跳注册同样标注不实现。
- 第三方入口按 OAuth 配置显示，MVC 跳转 `/Sso/Login/{name}`；登录成功后回到 `returnUrl`。

### 4.2 壳层与导航

- 264px 浅色侧栏；父级菜单可展开，当前子项高亮，父级自动展开；顶部工具栏含刷新、全屏、语言、主题。
- 菜单搜索支持名称/拼音/首字母（后端菜单字段 `pinYin` / `initials`）；无匹配显示空提示。
- 通知铃铛未读角标 + 最近消息；租户切换仅在 `enableTenant=true` 时显示；用户下拉含工作台、个人中心、安全中心、退出。
- ≤992px 侧栏变为抽屉；多标签为 SPA 专属，本皮肤不实现，刷新与分享由 URL 承担。

### 4.3 列表页

- 工具栏按钮按权限渲染：新增 0x02、导入 0x02、导出 0x20、删除 0x08；图表入口标注 API 版（MVC 在表格上下渲染 Charts/Charts2）。
- 批量条选中后出现；支持批量启用/停用/删除；删除全部要求带当前查询条件，无条件时禁用或由后端拒绝。
- 查询控件覆盖关键字、布尔单选、枚举、数据源下拉、日期区间、数值区间、地区级联、LOV；更多条件可折叠，重置按钮归位。
- 表格覆盖 Boolean、枚举、Map/数据源、日期、整数、金额、百分比、时长、图片、文件、大文本省略、Markdown、Json、颜色、图标、地区、LOV、IP（悬浮归属地）、超链接、彩色文字、行底色；底部统计行按同列格式显示合计。密码列不展示，密码控件只在表单出现。
- 空/加载/错误三张状态卡与危险操作确认样式同屏展示；真实确认使用页面底部 Bootstrap Modal。

### 4.4 表单与详情

- 分组卡片：账号信息、组织与权限、扩展属性；桌面三栏、平板两栏、手机单栏，大文本/富文本/Markdown/Json 占整行。
- 控件覆盖：文本、大文本、密码、布尔开关、数字、金额、百分比、日期/时间、下拉、多选、LOV、地区级联、时长、文件/图片上传、富文本、Markdown、Json、颜色、图标、树选择、Map、租户只读。
- 必填星号、字段说明、邮箱错误定位；`code=-2` + `fieldErrors` 映射到具体控件；未保存离开确认与 Ctrl+S 提示；底部操作栏吸底。
- 同屏只读详情以纯文本/徽标/链接呈现，包含 Markdown 渲染与 Json 折叠。

### 4.5 工作台

- 欢迎横幅显示问候、日期、系统状态、上次登录；KPI 卡左侧大数字/趋势，右侧柔和色 symbol。
- 登录趋势使用 ECharts（登录次数柱 + 活跃用户线）；数据来源 UserStat / MonitorData；主题切换后重绘。
- 快捷入口按权限过滤，过滤区域根菜单（`~`）；最近登录、服务器信息、待办与个人信息。
- 卡片可拖动排序、隐藏；布局保存/重置；MVC 调用 `IndexController.SaveOrder / HideWidget / ResetLayout`，写入 Parameter（Widget.Layout / Widget.Enable）。

### 4.6 通知

- 铃铛浮层展示未读角标、最近消息、查看全部；未读数轮询 `/Admin/NotificationRecord/NotifyCount`，60 秒一次。
- 消息中心支持分类、状态、时间、关键字筛选；已读/全部已读/处理/删除；偏好含站内信、邮件、短信、移动推送与免打扰。
- 通知偏好是皮肤侧配置界面；MVC 当前没有专用偏好端点，落地可保存到 Parameter 或按后端能力隐藏。
- F-03 SSE 实时流与 F-04 移动推送标注 API 版专属；MVC 以轮询兜底。

### 4.7 个人中心与安全

- 资料卡显示头像、显示名、角色、在线、登录次数、上次登录/IP、注册时间。
- 基本资料、修改密码、安全状态、第三方绑定（微信/钉钉/GitHub）、MFA、关闭账号、登录记录。
- 关闭账号调用 `UserController.CloseAccount`，强确认短语；MFA 与安全中心管理标注 API 版专属。

### 4.8 系统管理

- 角色权限树：左侧角色列表（系统管理员/运营主管/财务专员/访客），右侧菜单树 + 权限位（0x01/0x02/0x04/0x08/0x10/0x20）；父级勾选联动子级，部分选中显示中间态；租户未开启时不可授予租户管理。
- 用户角色分配：主角色 + 角色组（RoleId / RoleIds）；数据范围；MVC 走 User 实体编辑。
- 设置中心 Tabs：站点（Sys）、魔方（Cube）、核心（Core）、星标（Star）、数据模型（XCode）5 个单对象；邮件、短信、OAuth、参数 4 个列表型配置；其余配置页可独立打开。
- 文件管理：上传/下载/删除/压缩/解压/复制/移动；按 `CubeSetting.EnableFileManager` 显示；存储占用提示。
- 无专用视图降级：MVC 没有 `/meta`；接口型控制器或无专用 Razor 视图时显示说明页，提供返回工作台/通知/实体列表入口，不白屏、不 404。

### 4.9 状态页

- 403 无权限（权限位提示）、404 未找到、500 服务错误（TraceId + 复制）、401 登录过期、429 请求频繁（30 秒倒计时）。
- 加载骨架、空状态、操作反馈 Toast、危险操作确认（清空表需输入确认短语）。
- 错误页保留品牌与返回入口；401 跳登录、403/404/500 状态页、429 限流提示与后端 AccessRule / 网关策略对齐。

---

## 5. 落地映射

### 5.1 视图文件

| 屏 | 真实视图 / 控制器 |
|----|-------------------|
| 登录 | `NewLife.Cube.Metronic/Areas/Admin/Views/User_Metronic3/Login.cshtml`、`_Login_Login.cshtml`、`_Login_Register.cshtml`、`_Login_Forgot.cshtml`；`Areas/Admin/Controllers/UserController.cs`（Login / Register / Logout / Info / ChangePassword / Binds / CloseAccount） |
| 壳层 | `Views/Metronic3/_Layout.cshtml`、`_Layout_Aside.cshtml`、`_Layout_Aside_Menu.cshtml`、`_Layout_Aside_MenuItem.cshtml`、`_Layout_Header.cshtml`、`_Layout_LoginUser.cshtml`、`_Layout_Footer.cshtml`、`_Layout_Nav.cshtml`；菜单 `ManageProvider.Menu`；通知 `NewLife.CubeNC/Views/Shared/_NotifyBell.cshtml` |
| 列表 | `Views/Metronic3/List.cshtml`、`_List_Toolbar.cshtml`、`_List_Toolbar_Adv.cshtml`、`_List_Search.cshtml`、`_List_Toolbar_Search.cshtml`、`_List_Data.cshtml`、`_List_Data_Item.cshtml`、`_List_Data_Action.cshtml`、`_List_Pager.cshtml`、`_ListTree_Data.cshtml`；统计行 `NewLife.CubeNC/Views/Shared/_List_Data_Stat.cshtml` |
| 表单 | `Views/Metronic3/Form.cshtml`、`AddForm.cshtml`、`EditForm.cshtml`、`Detail.cshtml`、`ObjectForm.cshtml`、`_Form_Body.cshtml`、`_Form_Group.cshtml`、`_Form_Item.cshtml`、`_Form_String.cshtml`、`_Form_BigText.cshtml`、`_Form_DateTime.cshtml`、`_Form_Boolean.cshtml`、`_Form_Action.cshtml`；共享 `NewLife.CubeNC/Views/Shared/_Form_Header.cshtml`、`_Form_Footer.cshtml`、`_Form_Editor.cshtml`、`_Form_File.cshtml`、`_Form_Map.cshtml`、`_Form_ListBox.cshtml` |
| 工作台 | `NewLife.CubeNC/Areas/Admin/Index/IndexController.cs`（Index / Dashboard / SaveOrder / HideWidget / ResetLayout / MonitorData）；`Areas/Admin/Views/Index/Main.cshtml`、`Dashboard.cshtml`；`Areas/Admin/Views/Widgets/QuickLink.cshtml`、`LoginLog.cshtml` |
| 通知 | `NewLife.CubeNC/Areas/Admin/Controllers/NotificationRecordController.cs`（NotifyCount / NotifyRecent / NotifyMarkRead / NotifyMarkAllRead）；`Views/Shared/_NotifyBell.cshtml`；消息列表复用 `NotificationRecord` 只读实体列表视图 |
| 个人中心 | `Areas/Admin/Views/User/Info.cshtml`、`ChangePassword.cshtml`、`Binds.cshtml`；`UserController.Info / ChangePassword / Binds / CloseAccount` |
| 系统管理 | `Areas/Admin/Views/Role/SetPermission.cshtml`（角色权限树）；`RoleController`；配置控制器 `CoreController`、`CubeController`、`SysController`、`StarController`、`XCodeController`；列表型 `MailConfigController`、`SmsConfigController`、`OAuthConfigController`、`ParameterController`；文件 `FileController` + `Areas/Admin/Views/File/Index.cshtml`；降级 `ObjectForm.cshtml` / `CubeIndex.cshtml` |
| 状态页 | `NewLife.CubeNC/Controllers/HomeController.cs`（Error）、`NewLife.CubeNC/Views/Shared/Error.cshtml`；401/403 分流与 AccessRule 限流由授权/中间件处理 |

### 5.2 现有端点（不发明接口）

| 场景 | 端点 / 机制 |
|------|-------------|
| 登录 / 注册 / 退出 | `POST /Admin/User/Login`、`POST /Admin/User/Register`、`/Admin/User/Logout` |
| Challenge / 验证码 | `GET /Auth/Challenge`（MVC 现有登录脚本已调用）；图形验证码 API 版 `GET /Auth/Captcha`，MVC 待接入 |
| 第三方入口 | `/Sso/Login/{name}`（微信/钉钉/GitHub/企业 SSO） |
| 列表 | `/Admin/User`（Index + 查询字符串）；导出 `ExportExcel` / `ExportCsv` / `ExportXml` / `ExportJson` / `ExportZip`；删除选中 `DeleteSelect`、删除全部 `DeleteAll`；导入 `Import` |
| 工作台 | `/Admin/Index`（Main / Dashboard）、`SaveOrder`、`HideWidget`、`ResetLayout`、`MonitorData` |
| 通知 | `/Admin/NotificationRecord/NotifyCount`、`NotifyRecent?size=8`、`NotifyMarkRead`、`NotifyMarkAllRead`；列表 `?channel=InApp` |
| 个人中心 | `/Admin/User/Info`、`/Admin/User/ChangePassword`、`/Admin/User/Binds`、`/Admin/User/CloseAccount` |
| 角色权限 | `Role/SetPermission`（MVC）；API 对照 `/api/Admin/Role/PermissionTree` + `SavePermission` |
| 文件 | `/Admin/File/Index`、`Upload`、`Download`、`Delete`、`Compress`、`Decompress`、`Copy`、`Move`、`Paste` |
| 配置 | `/Admin/Sys`、`Cube`、`Core`、`Star`、`XCode`、`MailConfig`、`SmsConfig`、`OAuthConfig`、`Parameter` |

> MFA、短信/邮箱验证码登录、OAuth 回跳注册、SSE 实时流、移动推送、AI 助手不在 MVC 本设计稿落地范围；相关入口要么不渲染，要么显示“API 版专属，本项目不实现”的说明。

---

## 6. 迁移与风险

### 6.1 jQuery 插件

| 插件 | 当前用途 | 迁移建议 |
|------|----------|----------|
| `bootstrap-multiselect` | 下拉多选（角色、标签） | Bootstrap 5 原生 `<select multiple>` + 自写标签，或 Metronic 8 的 Select2（需确认 bundle） |
| `datetimepicker` / `daterangepicker` | 日期、日期区间 | 原生 `input[type=date]` / `datetime-local`，或 flatpickr（按需加载） |
| `bootstrap-switch` | 布尔开关 | 原生 checkbox + `.form-check.form-switch`，或设计稿的 `kt-switch` 纯 CSS |
| `artDialog` | 删除/提示弹窗 | Bootstrap 5 Modal（设计稿底部 `confirmModal`） |
| `jQuery` 批量选择脚本 | 全选/批量按钮启用 | 原生 `querySelectorAll` + `change` 事件（设计稿已给出） |
| `jQuery` 双击编辑、表单标签宽度 | 列表/表单交互 | 原生 dblclick / CSS Grid，移除 resize 计算 |

### 6.2 插件 bundle 与 Bootstrap

- Metronic 7 的 `plugins.bundle.js/css` 内含 jQuery 和旧插件；Metronic 8 的 `assets/plugins/global/plugins.bundle` 是另一套版本。**不要同时加载两套 Bootstrap**，否则 Modal/Dropdown 行为互相覆盖。
- BS4 → BS5：`data-toggle` → `data-bs-toggle`、`data-target` → `data-bs-target`、`data-dismiss` → `data-bs-dismiss`；`.dropdown-menu-right` → `.dropdown-menu-end`；`.btn-block` → `.w-100`；`.form-group` 拆分；`.custom-select` / `.custom-control` → `.form-select` / `.form-check`；`.text-right` → `.text-end`；`.ml-*` / `.mr-*` → `.ms-*` / `.me-*`。
- Metronic 7 `KTApp` / `KTMenu` / `KTUtil` 与 Metronic 8 的 `data-kt-menu` API 不同；设计稿已改为原生 JS + Bootstrap Data API，迁移时不要把两套 KT JS 混用。
- 主题：BS4 无原生暗色变量，路线 B 需为每个组件写覆盖；路线 A 可直接用 `data-bs-theme="dark"` + 令牌。

### 6.3 图标体系

- 数据库菜单图标可能是 `fa-*`、`flaticon-*`、`la-*` 或 Element Plus 名称。落地需建立一张 `ICON_MAP`：
  - Element Plus 名（`Monitor`、`UserFilled`、`Odometer`、`DataBoard` 等）→ 当前皮肤图标；
  - `flaticon-*` / `la la-*` → FontAwesome 6 或 KeenIcons；
  - 未知图标回退到通用 `fa-circle`，不能出现空图标。
- 图标选择器（表单）按跨皮肤约定存 Element Plus 名称；渲染时映射，不要把 FA 类名直接存进数据库。
- 菜单 `Icon` 为 `fa-table` 时可直接使用 FA6；若仍用 LineAwesome，需要保留 `la` CSS 或批量迁移。

### 6.4 其他风险

| 风险 | 影响 | 处理 |
|------|------|------|
| 图形验证码未在 MVC 登录渲染 | 设计稿与现状不一致 | 接入 `CaptchaScene`/图形验证码服务后显示；未接入时按配置隐藏，不伪造接口 |
| 短信/邮箱登录与任务书冲突 | 现状代码有 `EnableSms/EnableMail` Tab | 以配置驱动为准；任务书要求默认不展示，落地前确认产品口径 |
| 租户切换入口 | MVC 有 `TenantContext` / `TenantSetting`，但无统一 `SwitchTenant` MVC Action | 复用租户设置或新增受控 Action；不要在前端直接改 TenantId |
| 25 列宽表 | 服务端渲染 DOM 体积、横向滚动体验 | 只渲染当前页；列设置持久化；必要时固定操作列；2K/4K 可利用宽度 |
| ECharts 全局加载 | 非工作台页面增加体积 | 仅在工作台/含图表页加载；`echarts.dispose()` + resize |
| 暗色主题对比度 | 部分软底徽标在暗色下偏暗 | 已补暗色徽标/提示色；落地后做对比度检查 |
| 商业模板授权 | Metronic 8 资产使用范围 | 使用仓库已授权资产；不要把 Metronic CDN 暴露给最终用户；发版前确认 license |
| 缓存/版本 | 新旧 CSS/JS 混用导致布局错乱 | 静态资源加 `?v=程序集版本`（现有 `_Layout` 已有 `ver`）；升级后清理 CDN/浏览器缓存 |

---

## 7. 验收清单

### 7.1 设计稿结构

- [x] 单文件 HTML，UTF-8 无 BOM，`lang="zh-CN"`，含 meta description 与标题“Metronic 皮肤设计稿 - 魔方”。
- [x] 固定设计稿工具条：9 屏按钮、明暗切换、1440/2560/390 宽度示意；切屏同步 `location.hash`。
- [x] 9 个 `section.screen`：`screen-login`、`screen-shell`、`screen-list`、`screen-form`、`screen-workbench`、`screen-notify`、`screen-account`、`screen-admin`、`screen-status`；每屏 `.spec-bar` 含功能编号、标题与用途。
- [x] `:root` 令牌逐项注释；`[data-theme="dark"]` 覆盖；圆角不超过 12px；间距 4/8/12/16/24/32。
- [x] 9 屏真实中文数据，无假文、无任务占位符、无空 `href="#"`。
- [x] HTML 注释标注功能编号、真实视图与端点；危险操作有 Bootstrap Modal 样式与强确认短语。
- [x] 图标按钮有 `aria-label` / `title`，焦点态可见；图片有 alt。

### 7.2 屏幕内容

- [x] 登录：左品牌渐变 + 内联 SVG、右登录卡；密码/图形验证码/第三方/语言；注册/找回/激活/MFA 状态卡与 MVC 标记。
- [x] 壳层：多级菜单、图标、高亮、折叠、面包屑、菜单搜索、用户下拉、通知铃铛、租户切换、刷新/全屏/语言/主题。
- [x] 列表：工具栏 + 批量条 + 8 类查询（含折叠/重置）+ 25 列全 ItemType + 彩色文字/行底色 + 统计行 + 分页 + 空/加载/错误 + 确认样式。
- [x] 表单：分组 + 三栏栅格 + 全控件（地区级联/时长/文件/图片/富文本/Markdown/Json/颜色/图标/密码/LOV/多选/树选择）+ 必填/说明/错误 + 未保存确认 + 底部操作栏 + 只读详情。
- [x] 工作台：欢迎横幅、KPI、登录趋势、快捷入口、最近登录、服务器信息、待办、布局操作。
- [x] 通知：铃铛浮层、筛选、消息中心操作、通知偏好、轮询说明。
- [x] 个人中心：资料、安全状态、改密、第三方绑定、MFA、关闭账号、登录记录。
- [x] 系统管理：权限树、角色分配、9 个设置 Tab、文件管理、无专用视图降级。
- [x] 状态页：403/404/500/401/429 + 加载/空态 + Toast + 危险确认。

### 7.3 响应式与主题

- [x] ≤992px 侧栏变抽屉，面包屑隐藏，表单单列，表格横向滚动，工具栏按钮换行。
- [x] 390px 预览：设计稿框架居中、卡片单列、KPI 单列、通知/工作台/系统管理均无页面级横向溢出。
- [x] 1440px：标准三栏表单、四列 KPI、三层通知布局；操作列可通过表格横滚到达。
- [x] 暗色：页面/卡片/输入/表格/弹层/徽标/提示均使用令牌；已用 1440 与 390 截图核对。

### 7.4 MVC 边界

- [x] 无多标签、无表格/图表视图切换、无客户端路由；新增/编辑为独立页。
- [x] 登录短信/邮箱、MFA、OAuth 回跳、通知 SSE、移动推送、AI 助手均明确标注 API 版专属或不实现。
- [x] 图形验证码已画出但标注为实现前置；未虚构新的 MVC 端点。
- [x] 租户切换、角色权限、设置中心、文件管理均映射到现有 MVC 控制器或真实 API 对照。

### 7.5 自检数据与证据

| 项 | 结果 |
|----|------|
| `<section` / `</section>` | 9 / 9 |
| 屏幕 id | 9 个，无重复 id |
| 假文 / 任务占位词 | 0 / 0 |
| 空 `href="#"` | 0 |
| 文件规模 | 6,034 行 / 509 KB |
| HTML 标签平衡 | Python HTMLParser：0 错误、0 未闭合 |
| 交互冒烟测试 | 9 屏切换、390 宽度、明暗切换、语言切换、菜单搜索、侧栏折叠、列设置、批量条、查询折叠、确认弹层、验证码刷新、未保存确认、工作台隐藏/恢复均通过 |
| 视觉核对 | 1440 亮色、1440 暗色、390 移动端截图；无页面级横向溢出 |

> 设计稿不运行构建；验证以 HTML 解析、浏览器交互冒烟和截图为准。生产迁移需按第 2.2 节顺序逐屏编译与 E2E 回归。

---

（完）
