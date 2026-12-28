# AdminLTE 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03 | 状态：设计稿待评审
>
> 配套文件：[AdminLTE-设计稿.html](AdminLTE-设计稿.html)（单文件交互设计稿，9 屏 + 设计稿工具条）
>
> 依据：[设计稿 README](../README.md)、[皮肤功能清单](../../皮肤功能清单.md)、[皮肤设计规范](../../皮肤设计规范.md)、[皮肤完成度对比报告](../../皮肤完成度对比报告.md)

---

## 1. 概述

**一句话结论**：本设计稿把 AdminLTE 皮肤从 AdminLTE 3.1 + Bootstrap 4.6 升级为 AdminLTE 4.10 + Bootstrap 5.3，视觉保持“经典蓝白后台”，同时按《皮肤功能清单》补齐登录、壳层、列表、表单、工作台、通知、个人中心、系统管理与状态页的页面规格。

- **设计目标**：经典蓝白、白卡片细边框、浅灰表头、紧凑工具栏；KPI 使用 `small-box` 语义色；信息块使用 `info-box`；暗色由 `html[data-bs-theme="dark"]` 驱动。
- **MVC 定位**：Razor 服务端渲染。无多标签、无列表/图表视图切换、表单为独立页、登录为服务端页、通知默认轮询；URL 路由天然满足深链接。SPA 专属条款（B-05、C-12 等）只标注“不适用”，不参与对照。
- **功能范围**：覆盖 A-01 ~ A-08、B-01 ~ B-10、C-01 ~ C-11、D-01 ~ D-06、E-01 ~ E-02、F-01 ~ F-03、G-01 ~ G-03、H-01 ~ H-07、J-01 ~ J-05 的页面与交互。P2 项中的 AI 助手（I-01）、移动端推送（F-04）不在本轮设计稿范围；独立 AI 诊断（E-03）已废弃并禁止恢复，系统诊断由 AI 助手承接。
- **设计原则**：真实中文业务数据；每个数据区有正常态与加载/空/错误态；字段类型按 ItemType 全覆盖；按钮标注权限位；危险操作二次确认；图标按钮带 `aria-label` 或 tooltip；界面文案走词表，字段名/列头/枚举由后端按语言下发。
- **交付边界**：本次只新增两个文件（本说明 + HTML 设计稿），不改皮肤代码、不改共享视图、不跑构建；落地按第 5 节映射逐项实施。

### 1.1 关键取舍

| 取舍 | 结论 | 理由 |
|------|------|------|
| 壳层是否保留 iframe | **推荐去掉 iframe**，`_Layout.cshtml` 直接承载 `app-wrapper`；过渡期可保留旧 `CubeIndex` | iframe 会破坏 URL 深链接、响应式与无障碍语义；去掉后 URL 路由天然满足规范 6.1 |
| 是否继续使用 jQuery 插件 | **AdminLTE 4 页面不加载 jQuery**；日期用原生控件、多选用 Tom Select、开关用 Bootstrap `form-switch` | AdminLTE 4 + Bootstrap 5 原生不依赖 jQuery；jQuery 插件与 Bootstrap 5 兼容性差，且增加 CSP 与体积负担 |
| 图表位置 | **固定在表格上方**（MVC `ViewBag.Charts`），不做“表格/图表”切换 | C-12 为 SPA 专属；MVC 保持既有 Charts/Charts2 机制，避免新增前端路由状态 |
| 暗色实现 | AdminLTE 4 原生 `data-bs-theme` + `localStorage["lte-theme"]`；ECharts 重新初始化 | 与 AdminLTE 4 主题机制一致；图表颜色需随主题重建，不能只靠 CSS 反色 |
| 390 宽度示意 | 工具条用 `body.sim-390` 模拟；真实设备由 Bootstrap 媒体查询处理；支持 `?w=390` 深链接 | Bootstrap 媒体查询按真实视口计算，无法仅靠容器宽度触发；CSS 模拟用于评审，真机以浏览器响应式为准 |
| 登录页归属 | 复用共享 `Admin/Views/User/Login.cshtml` 的安全逻辑，视觉按本稿改造 `cube-login.css`，必要时新增 AdminLTE 登录局部视图 | 避免复制认证逻辑；密码 Challenge、验证码、第三方回调仍由服务端控制 |

---

## 2. 技术栈与版本

### 2.1 版本对照

| 组件 | 现状（皮肤内） | 设计稿 | 说明 |
|------|----------------|--------|------|
| AdminLTE | **3.1.0**（`wwwroot/Content/adminlte/css/adminlte.min.css`） | **4.10.4** | 采用 app-wrapper / app-header / app-sidebar / app-main 新布局与 `data-lte-toggle` |
| Bootstrap | **4.6.0**（AdminLTE 3 内置） | **5.3.9** | 去掉 jQuery；使用 5.x 工具类、表单校验、`data-bs-*`、原生暗色 |
| FontAwesome | 5.x（`fontawesome-all.min.css`） | **6.7.2** | 图标名升级，保留 `fa-solid`/`fa-regular`/`fa-brands` |
| ECharts | 既有 `_ECharts.cshtml` 引用版本 | **6.1.0** | 工作台与列表图表；主题切换需 dispose + init |
| jQuery | **3.6.0**（`_Layout.cshtml` 头部加载） | **不再引入** | AdminLTE 4 无需 jQuery；共享视图中依赖 jQuery 的局部视图由皮肤级重载替换 |
| 日期控件 | `bootstrap-datetimepicker`（jQuery） | 原生 `date` / `datetime-local`，可选 Flatpickr | 默认零依赖；需要区间/时区增强时再引入 Flatpickr 4.x |
| 多选控件 | `bootstrap-multiselect`（jQuery） | **Tom Select 2.x** | 支持搜索、标签、远程数据源；LOV 多选复用 |
| 开关 | `bootstrap-switch`（jQuery） | Bootstrap 5 `.form-switch` | 无插件、可访问性更好 |
| 验证码 | 服务端 SVG（`DrawingCaptchaService`） | 不变 | 仅重新排版，不改变生成与校验逻辑 |

### 2.2 升级理由

1. **AdminLTE 4 是当前维护线**：3.x 已停止功能更新；4.x 使用 Bootstrap 5，移除 jQuery 依赖，符合现代 CSP 与性能要求。
2. **暗色与主题能力**：AdminLTE 4 原生支持 `data-bs-theme`，无需再维护一套深色覆盖 CSS。
3. **布局语义更清晰**：`app-wrapper`/`app-header`/`app-sidebar`/`app-main` 比 3.x 的 `content-wrapper`/`main-sidebar` 更利于服务端布局与响应式。
4. **组件一致性**：`small-box`、`info-box`、`card-outline`、`form-switch` 与 Bootstrap 5 表单校验可直接组合，减少自定义 CSS。

### 2.3 升级影响

- **静态资源**：`wwwroot/Content/adminlte/**` 需要整体替换为 4.10.4 产物（CSS、JS、webfonts）；`AdminLTEService.cs` 的内嵌资源路径不变，但包体与文件清单变化，发版前需核对 `EmbeddedResource`。
- **共享视图**：`_Layout.cshtml`、`_Index_Navbar.cshtml`、`_Left*.cshtml`、`_List_Data.cshtml`、`_Layout_Nav.cshtml` 需重写；共享局部视图（`_List_Toolbar*`、`_List_Pager`、`_Form_*`）仍含 Bootstrap 3/4 类名，必须做 **AdminLTE 皮肤级重载**，不能直接改共享视图，否则会连带影响 ACE / layui。
- **浏览器支持**：不再支持 IE11；目标 Chrome / Edge / Safari / Firefox 最近两个大版本。
- **主题切换**：`data-bs-theme` 切换后，ECharts、表格、卡片、代码块都要按暗色令牌重新着色；设计稿已在工作台图表做演示。
- **版本锁定**：CDN 仅用于设计稿预览；生产环境必须使用皮肤内本地静态资源，并锁定 AdminLTE 4.10.4 / Bootstrap 5.3.9 / FontAwesome 6.7.2 / ECharts 6.1.0，禁止使用 `latest`。

---

## 3. 设计令牌

设计稿在 `:root` 定义令牌并逐项注释；实现时迁移为 `wwwroot/Content/adminlte/adminlte-ui.css` 的 CSS 变量，同时映射 Bootstrap 5 的 `--bs-primary-rgb`、`--bs-link-color` 与 AdminLTE 的 `--lte-sidebar-width`。

| 类别 | 令牌 | 值 | 用途 |
|------|------|-----|------|
| 字体 | `--font-sans` | `"PingFang SC","Microsoft YaHei",system-ui,...` | 中文优先的系统字体栈 |
| 字号 | `--fs-page-title` | 20px | 页面标题 |
| 字号 | `--fs-card-title` | 16px | 卡片标题 |
| 字号 | `--fs-body` | 14px | 正文 |
| 字号 | `--fs-caption` | 12px | 辅助文字/表头 |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32px | 统一留白 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | 4 / 8 / 12px | 不超过 12px |
| 阴影 | `--shadow-card` | `0 1px 2px rgba(15,23,42,.045)` | 卡片（边框为主） |
| 阴影 | `--shadow-pop` | `0 14px 34px rgba(15,23,42,.16)` | 下拉/弹层/Toast |
| 主色 | `--brand` | **#0d6efd** | 链接、主按钮、当前菜单、焦点 |
| 主色 | `--brand-strong` | #0a58ca | hover / 深色文字 |
| 主色 | `--brand-soft` | #e7f1ff | 规格条、批量条、选中背景 |
| 辅助色 | `--brand-classic` | #3c8dbc | AdminLTE 经典蓝，保留在 Logo 渐变与图表第二序列 |
| 语义 | `--success` / `--warning` / `--danger` / `--info` | #198754 / #f59e0b / #dc3545 / #0dcaf0 | 仅表达语义 |
| 业务色 | `--purple` | #6f42c1 | KPI“业务”语义色 |
| 中性 | `--bg-page` / `--bg-card` | #f4f6f9 / #ffffff | 页面背景 / 卡片 |
| 中性 | `--border` / `--border-soft` | #dee2e6 / #eef1f4 | 外框 / 行分隔 |
| 中性 | `--text-1` / `--text-2` / `--text-3` | #212529 / #5c6773 / #8a939e | 主文 / 次文 / 弱文 |
| 表头 | `--table-head-bg` | #f5f7fa | 列表表头浅灰 |
| 尺寸 | `--control-h` | 32px | 紧凑工具栏与查询控件 |
| 尺寸 | `--lte-sidebar-width` | 250px | AdminLTE 侧栏宽度 |
| 尺寸 | 顶栏 / 设计工具条 | 56px / 56px | 产品顶栏 / 设计稿工具条（后者不属于产品 UI） |
| 暗色 | `--bg-page` / `--bg-card` | #11151c / #1a2029 | 暗色页面 / 卡片 |
| 暗色 | `--border` / `--border-soft` | #2b3440 / #242c36 | 暗色边框 |
| 暗色 | `--text-1` / `--text-2` / `--text-3` | #e6e9ee / #aab4c0 / #7c8794 | 暗色文字层级 |
| 暗色 | `--table-head-bg` | #202834 | 暗色表头 |

**KPI 语义色**：蓝 `text-bg-primary` 总量、绿 `text-bg-success` 增长、青 `text-bg-info` 实时、橙 `text-bg-warning` 预警、红 `text-bg-danger` 异常、紫 `--purple` 业务。工作台本稿固定 4 张 KPI（用户总数 / 今日登录 / 在线用户 / 24h 日志），语义色图例同屏展示 6 色。

**映射约定**：`--brand` 映射 `--bs-primary-rgb: 13,110,253`；链接色 `--bs-link-color`；侧栏宽度 `--lte-sidebar-width`。所有自定义组件使用令牌，不在页面内写死颜色。

---

## 4. 九屏说明

| # | 屏幕 | 锚点 | 覆盖功能 | 关键内容 |
|---|------|------|----------|----------|
| 1 | 登录与账号 | `#screen-login` | A-01 ~ A-08、J-01 | 品牌区、登录卡片、图形验证码、第三方、语言、账号状态卡 |
| 2 | 壳层与导航 | `#screen-shell` | B-01 ~ B-10、J-02 | 深色侧栏、多级菜单、折叠、搜索、面包屑、用户区、铃铛、租户 |
| 3 | 列表页 | `#screen-list` | C-01 ~ C-11、J-02、J-04 | 工具栏、批量条、查询区、图表、表格、统计行、分页、三态 |
| 4 | 表单与详情 | `#screen-form` | D-01 ~ D-06、J-02 | 分组卡片、响应式栅格、全部 ItemType、错误态、只读详情 |
| 5 | 工作台 | `#screen-workbench` | E-01、E-02 | 欢迎横幅、4 KPI、ECharts、快捷入口、系统/个人信息、最近登录、布局 |
| 6 | 通知 | `#screen-notify` | F-01 ~ F-03 | 分类、筛选、已读/处理/删除、通知偏好、轮询/SSE 降级 |
| 7 | 个人中心与安全 | `#screen-account` | G-01 ~ G-03 | 资料、改密、绑定手机/邮箱、第三方、MFA、关闭账号、登录记录 |
| 8 | 系统管理 | `#screen-admin` | H-01 ~ H-07 | 角色权限树、用户角色分配、设置中心 Tabs、文件管理、无 meta 降级 |
| 9 | 状态页 | `#screen-status` | B-08、J-02、J-03 | 401/403/404/429/500、加载页、危险确认、Toast、权限按钮显隐 |

### 4.1 登录与账号（A 组）

- 左侧品牌区：内联 SVG 魔方 Logo、系统名“新生命魔方”、标语、四项能力点；右侧卡片：密码登录、图形验证码、记住用户名、第三方/SSO、语言切换。
- **MVC 实现**：密码登录、用户名注册、第三方已绑定登录、图形验证码、退出登录（`/Admin/User/Login`、`Register`、`Logout`）。
- **API 版专属，MVC 不实现**：短信/邮箱验证码登录、找回密码界面、账号激活界面、MFA 二次验证、OAuth 回跳注册；设计稿以 5 张小状态卡明确标注，避免误以为 MVC 已具备。
- 密码提示注明 Challenge-Response 非对称加密按后端安全配置启用；登录失败/锁定提示由服务端返回。

### 4.2 壳层与导航（B 组）

- 顶栏：侧栏开关、工作台入口、部署环境；右侧租户切换、通知铃铛（未读 5）、全屏、用户下拉（工作台/个人中心/安全中心/退出）。
- 侧栏：品牌、菜单搜索（名称/拼音/首字母）、多级菜单（工作台/系统管理 > 用户、角色、菜单、参数、日志/文件管理/通知中心）、当前高亮、折叠为 64px 图标栏、版本信息。
- 面包屑：首页 > 一级 > 二级 > 当前页；菜单 `visible=false` 不渲染、`newWindow` 新窗口、`~` 根菜单不作为入口。
- 租户切换：`enableTenant=true` 时显示当前租户与可切换列表，切换后整页刷新；未开启或无切换项时整块不渲染。
- **不适用**：B-05 多标签（SPA 专属）；B-10 手机深度适配仅做到基础兼容（抽屉、单列、不破版）。

### 4.3 列表页（C 组）

- 工具栏：新增（0x02）、导入（自动识别 Excel/Csv/Json/Zip）、导出（Excel/Csv/Json/Xml/Zip，0x20）、刷新、图表、列设置、高级▾（删除选中/删除全部/清空表/备份/恢复）。
- 批量条：选中后出现，显示“已选 3 项”，批量启用/停用/删除（0x08）、取消选择；无选中时隐藏。
- 查询区：关键字、布尔单选、枚举单选、枚举多选、数据源单选、数据源多选、日期区间、数值区间、地区级联、LOV、树选择；条件多时折叠；查询/重置。
- 图表：MVC 固定在表格上方；本稿用 ECharts 柱线组合展示新增/活跃；不做表格/图表视图切换（C-12 不适用）。
- 表格：覆盖布尔、枚举、Map/数据源、树、日期时间、整数/金额/百分比、时长、图片、文件、大文本省略、富文本、Markdown、Json、颜色、图标、地区、LOV、超链接、彩色文字、行底色、密码掩码、统计行；列宽不足时横向滚动，操作列 sticky 右侧常驻。
- 状态：空状态（图标+引导）、加载（骨架屏+spinner）、错误（错误码+重试）；分页含总数、页码、每页条数。
- 危险操作：删除选中、删除全部、清空表均二次确认；清空表要求输入 `CLEAR`，仅开发模式 + 系统管理员可见。

### 4.4 表单与详情（D 组）

- 表单为独立页；分组卡片：账户与身份、组织角色与地区、资料与展示、内容与配置、权限与安全。
- 栅格：普通字段 `col-12 col-md-6 col-xl-4`；大文本/富文本/Markdown/Json 全宽。
- 控件：文本、数字、金额、百分比、日期、日期时间、下拉、多选标签、树选择、地区四级级联、时长（时:分:秒）、文件、图片预览、富文本、Markdown 双栏、Json 编辑器、颜色、图标、密码（留空不修改/清空密码）、LOV、Map 角色、IP、URL、开关。
- 校验：必填红星、字段说明、`is-invalid` + `invalid-feedback`、`aria-invalid`、`aria-describedby`。
- 交互：未保存确认条、底部 sticky 操作栏（取消/保存并继续/保存，0x04）、加载/保存反馈。
- 只读详情：同屏展示按 ItemType 渲染的文本、金额、百分比、时长、图片、文件、富文本、Json、密码“不显示”、MFA 状态。

### 4.5 工作台（E 组）

- 欢迎横幅：问候、日期、系统状态、今日新增、待审批、刷新/编辑布局/保存布局。
- 4 张 `small-box` KPI：用户总数（蓝）、今日登录（绿）、在线用户（青）、24h 日志（橙）；语义色图例展示蓝/绿/青/橙/红/紫。
- ECharts 曲线卡：CPU/内存近 24 小时，30 秒刷新；暗色主题重新初始化。
- 快捷入口：用户、角色、菜单、参数、通知、文件；过滤 `~` 根菜单。
- 信息卡：系统信息（`info-box` CPU/内存/磁盘 + 键值）、个人信息、最近登录。
- E-02：卡片拖动手柄、隐藏/恢复、保存/重置提示；MVC 走 `WidgetController.SaveOrder`（`Parameter` 的 `Widget.Layout`），API 版走 `GET/POST /api/Admin/Index/GetWidgetLayout|SaveWidgetLayout|ResetWidgetLayout`。

### 4.6 通知（F 组）

- 铃铛：未读数角标、最近 5 条、查看全部；点击条目进入消息中心。
- 消息中心：全部/系统/审批/告警/业务分类；状态/类型/关键字/时间筛选；标记已读、全部已读、处理、删除（二次确认）、通知偏好（站内信/邮件/短信/桌面 + 分类订阅）。
- 实时通道：MVC 默认轮询 `/Notify/Count` + `/Notify/Recent`，60 秒；SSE 可用时用 `/Notify/StreamTicket` + `/Notify/Stream` 升级；断线退避重连，不可用时静默降级。
- MVC 侧消息列表可复用 `NotificationRecord` 只读实体页（`/Admin/NotificationRecord?channel=InApp`）；分类/偏好需新增 `_List_Search` 与局部视图。

### 4.7 个人中心与安全（G 组）

- 资料：头像、显示名、角色、在线、登录次数、上次登录/IP、注册时间、部门、手机、邮箱。
- 改密：当前/新/确认密码、强度条、提示“修改后其他设备令牌失效”。
- 绑定：手机/邮箱已验证状态、换绑验证码、60 秒倒计时、目标联系方式验证。
- 第三方：微信/GitHub/钉钉/企业 SSO 的绑定/解绑状态与时间；解绑最后一个登录方式前须先设置密码。
- MFA：绑定二维码、6 位动态验证码、恢复代码；标注“API 版专属，MVC 不实现”。
- 关闭账号：危险区 + 二次确认（输入用户名 `zhangwei`）；说明角色/第三方解绑、令牌失效、日志保留。

### 4.8 系统管理（H 组）

- H-02 角色权限树：左侧角色列表（系统管理员/运营主管/财务专员/只读审计/普通用户），右侧菜单树 × 权限位（详情 0x01/新增 0x02/修改 0x04/删除 0x08/审批 0x10/导出 0x20），支持全选/展开、保存。
- H-03 用户角色分配：用户摘要、主角色、角色组（多选）、数据范围、租户；保存。
- H-04 设置中心：站点设置（单对象）、权限设置、界面设置、系统参数、邮件短信 Tabs；另列 OAuth 配置/值集/定时作业/工作台部件 4 个列表型配置的入口与路由。
- H-05 文件管理：路径、上传/新建文件夹/压缩/解压/复制/移动/删除、文件表格、配额；危险删除二次确认。
- H-07 无 meta 降级：`/Admin/Db` 等无 EntityFactory 的控制器显示说明页（原因、可用操作、接口文档、返回），不白屏/404。
- H-01 通用实体页由列表与表单两屏覆盖；H-06 其它系统页入口（数据库/模型/值集/定时作业/工作台部件/通知发送）。

### 4.9 状态页（B-08、J-02、J-03）

- 403 无权限：权限位说明 + 返回工作台/申请权限。
- 404 未找到：返回首页/用户管理。
- 429 限流：倒计时重试 + 返回登录。
- 500 错误：错误编号 + 重试/联系管理员。
- 401：跳转 `/Auth/Login?returnUrl={当前地址}`，登录后回原页。
- 加载页：spinner + 骨架屏 + 进度。
- 反馈：危险二次确认样式、成功/部分成功/失败/提示 Toast、权限按钮显隐规则。

---

## 5. 落地映射

### 5.1 设计模块 → 真实文件

| 设计模块 | 现有实现（真实文件） | 改造 / 新增 |
|----------|----------------------|-------------|
| 外层壳层（iframe） | `NewLife.Cube.AdminLTE/Views/AdminLTE/CubeIndex.cshtml`；`_Index_Navbar.cshtml` | 推荐去掉 iframe：由 `_Layout.cshtml` 直接输出 `app-wrapper`；过渡期可保留 `CubeIndex`，仅替换顶栏/侧栏为 AdminLTE 4 标记 |
| 内容页布局 | `Views/AdminLTE/_Layout.cshtml`（当前 Bootstrap 4 `content-wrapper`） | 重写为 `app-main` + `app-content` + `page-head` + `card-outline`；移除 jQuery 头部脚本；`RenderSection("css")` 调整到样式之后 |
| 侧栏菜单 | `_Left.cshtml`、`_Left_Item.cshtml`（硬编码 `fa-tachometer-alt` 等） | 改为 `sidebar-menu` 递归；增加菜单搜索、`active`/`menu-open`、图标映射；折叠 64px |
| 面包屑 | `_Layout_Nav.cshtml`（含 ACE `ace-icon`/`glyphicon`） | 改为 Bootstrap 5 `.breadcrumb` + `fa-house`；保留 `AllParents` 层级 |
| 页脚 | `_Layout_Footer.cshtml` | 使用 `app-footer`；版本/备案/帮助入口按 `PageSetting.EnableFooter` |
| 列表页框架 | `Views/AdminLTE/List.cshtml` | 保留 `ViewBag.Charts/Charts2` 位置；插入工具栏/查询/表格/分页卡片 |
| 列表表格 | `_List_Data.cshtml` | 增加 `table-wrap`/`table-cube`；修复现有 `<td class="@tdClass)">` 多右括号；操作列 sticky；统计行沿用 `_List_Data_Stat` |
| 工具栏/查询/分页 | 共享 `Views/Shared/_List_Toolbar.cshtml`、`_List_Toolbar_Adv.cshtml`、`_List_Toolbar_Batch.cshtml`、`_List_Toolbar_Search.cshtml`、`_List_Search.cshtml`、`_Common_List_Search.cshtml`、`_List_Pager.cshtml` | 在 `Views/AdminLTE/` 新增同名局部视图重载（不动共享视图）；批量条改为 Bootstrap 5；分页改 `.pagination` |
| 表单/详情 | `Views/Shared/AddForm.cshtml`、`EditForm.cshtml`、`Detail.cshtml`、`Form.cshtml`、`_Form_Group.cshtml`、`_Form_Item.cshtml`、`_Form_Action.cshtml`、`_Form_*` | 新增 `Views/AdminLTE/_Form_*` 与 `_Detail_*`：分组卡片、`form-grid`、sticky action、错误态；保留字段元数据驱动 |
| 登录页 | `Areas/Admin/Views/User/Login.cshtml`、`_Login_Login.cshtml`、`_Login_Register.cshtml`；`wwwroot/Content/cube-login.css` | 视觉改为左品牌 + 右卡片；保留 Challenge/验证码/第三方逻辑；新增 AdminLTE 登录局部视图或皮肤 CSS 变量；状态卡标注 MVC 边界 |
| 工作台 | `Areas/Admin/Views/Index/Dashboard.cshtml`；`Widgets/LoginLog.cshtml`、`Profile.cshtml`、`QuickLink.cshtml`；`WidgetController` | 按本稿布局重写；KPI/曲线/快捷/信息卡；E-02 布局保存复用 `WidgetController.SaveOrder`；监控数据可走 API |
| 通知 | 共享 `_NotifyBell.cshtml`；`NotificationRecordController`（`ReadOnlyEntityController<NotificationRecord>`，`/Admin/NotificationRecord?channel=InApp`） | 铃铛改 AdminLTE 下拉；新增 `NotificationRecord/_List_Search.cshtml`（分类/已读/时间/关键字）与皮肤局部视图；轮询 `/Notify/Count`、`/Notify/Recent` |
| 个人中心 | `Areas/Admin/Views/User/Info.cshtml`、`ChangePassword.cshtml`、`Binds.cshtml`、`MInfo.cshtml`、`MChangePassword.cshtml` | 改为“左资料 + 右分区卡片”；MFA/关闭账号标注 API 专属；绑定复用 `VerifyContact`/`SendCode` |
| 角色权限 | `Areas/Admin/Views/Role/SetPermission.cshtml`、`_Form_Group.cshtml` | 改为“左角色列表 + 右权限树”；表头权限位；保存 `POST /Admin/Role/SavePermission` |
| 用户角色 | `Areas/Admin/Views/User/EditForm`（通用）、`TenantUser/Manage.cshtml` | 增加主角色/角色组/数据范围/租户字段；复用 `RoleId`/`RoleIds` |
| 设置中心 | `Admin` 区 `CubeController`/`CoreController`/`SysController`/`MailConfigController`/`SmsConfigController`/`OAuthConfigController`/`LovController`/`CronJobController`/`WidgetController` 及通用表单 | 站点/权限/界面/系统/邮件短信 5 个单对象 Tabs；OAuth/值集/作业/部件 4 个列表入口；单对象保存沿用 `ConfigController<T>` |
| 文件管理 | `Areas/Admin/Views/File/Index.cshtml` | 路径/上传/压缩/解压/移动/删除/配额；删除二次确认；`CubeSetting.EnableFileManager` 控制菜单 |
| 无 meta 降级 | `Areas/Admin/Views/Db/Index.cshtml`、`Db/Tables.cshtml`、`Db/Entities.cshtml`；`DbController`、`XCodeController` | 新增 `_Status_NoMeta.cshtml` 说明页；无 `/meta` 不生成通用表格，展示原因/可用操作 |
| 状态页 | 共享 `NoPermission.cshtml`、`Error.cshtml` | 403/500 重做；新增 404/429/加载页局部视图；401 由认证中间件跳转 |
| 静态资源 | `NewLife.Cube.AdminLTE/wwwroot/Content/adminlte/**`；`AdminLTEService.cs` | 整体替换 4.10.4 + 5.3.9 + FA6 + ECharts 6.1；更新内嵌资源清单；生产禁用 CDN |
| 菜单图标 | `_Left_Item.cshtml` 使用数据库图标名（FA4/Element Plus 混合） | 新增 `MenuIconMap`（Element Plus → FA6，未知回退 `fa-circle`）；搜索使用 `pinYin`/`initials` |
| 前端脚本 | `_Layout.cshtml` 内联 jQuery 脚本（datetimepicker/multiselect/bootstrap-switch/双击行） | 拆为 `wwwroot/Content/adminlte/js/adminlte-ui.js`（原生 ES）：主题、菜单搜索、批量条、通知轮询、布局、校验、确认；双击行改事件委托 |

### 5.2 需新增的局部视图（建议清单）

```
Views/AdminLTE/
  _Page_Head.cshtml            ← 标题 + 用途 + 面包屑 + 右侧操作
  _Layout_User.cshtml          ← 顶栏用户下拉
  _Layout_Notify.cshtml        ← 铃铛 + 最近 5 条
  _Layout_Tenant.cshtml        ← 租户切换（enableTenant）
  _List_Toolbar_Adv.cshtml     ← 导出/导入/删除/开发模式
  _List_Toolbar_Batch.cshtml   ← 批量条
  _List_Search.cshtml          ← 查询区 + 折叠
  _List_Pager.cshtml           ← Bootstrap 5 分页
  _Form_Group.cshtml           ← 分组卡片
  _Form_Item.cshtml            ← 字段栅格 + 必填/错误/说明
  _Form_Action.cshtml          ← sticky 操作栏
  _Detail_Body.cshtml          ← 只读详情
  _Notify_List.cshtml          ← 消息中心列表
  _Account_Profile.cshtml      ← 个人资料
  _Account_Security.cshtml     ← 改密/绑定/MFA/关闭
  _Admin_PermissionTree.cshtml ← 角色权限树
  _Admin_FileManager.cshtml    ← 文件管理
  _Status_NoMeta.cshtml        ← 无 meta 降级
  _Status_Error.cshtml         ← 403/404/429/500
```

> 命名仅为建议；实现时优先复用共享视图的模型与字段元数据，不复制业务逻辑。

### 5.3 共享资源改动

| 资源 | 改动 |
|------|------|
| `wwwroot/Content/adminlte/css/adminlte.min.css` | 4.10.4 原版 |
| `wwwroot/Content/adminlte/css/adminlte-ui.css` | 新增：设计令牌、页面头、工具栏、表格、状态卡、登录、暗色补丁 |
| `wwwroot/Content/adminlte/js/adminlte.min.js` | 4.10.4 原版 |
| `wwwroot/Content/adminlte/js/adminlte-ui.js` | 新增：菜单搜索、批量条、主题、通知、布局、表单确认、ECharts 主题重建 |
| `wwwroot/Content/adminlte/webfonts/**` | FA 6.7.2 |
| `wwwroot/Content/adminlte/vendor/tom-select/**` | 若启用 Tom Select（多选/LOV） |
| `Views/AdminLTE/_Layout.cshtml` | 引用上述本地资源；不再引用 jQuery |

---

## 6. 迁移与风险

### 6.1 AdminLTE 4 破坏性变更

| 3.x / Bootstrap 4 | 4.x / Bootstrap 5 | 备注 |
|-------------------|-------------------|------|
| `content-wrapper`、`content-header`、`content` | `app-main`、`app-content`、`container-fluid` | 布局区块重排 |
| `main-sidebar`、`brand-link`、`sidebar` | `app-sidebar`、`sidebar-brand`、`sidebar-wrapper` | 侧栏结构变化 |
| `main-header navbar` | `app-header navbar` | 顶栏 |
| `data-widget="pushmenu"` | `data-lte-toggle="sidebar"` | 侧栏开合 |
| `data-widget="treeview"` | `data-lte-toggle="treeview"` | 多级菜单 |
| `data-widget="fullscreen"` | `data-lte-toggle="fullscreen"` | 全屏 |
| `data-card-widget="collapse"` | `data-lte-toggle="card-collapse"` | 卡片工具 |
| `small-box` 内 `<i class="icon fa ...">` | `small-box-icon` + `.small-box-footer` | 需重写 KPI 标记 |
| `ml-auto` / `mr-*` / `float-right` / `text-right` | `ms-auto` / `me-*` / `float-end` / `text-end` | 工具类 |
| `data-toggle` / `data-target` | `data-bs-toggle` / `data-bs-target` | Bootstrap 5 |
| `form-group` | `mb-3` | 表单结构 |
| `custom-select` / `custom-control` / `custom-switch` | `form-select` / `form-check` / `form-switch` | 原生控件 |
| `input-group-append/prepend` | `input-group-text` | 输入组 |
| `badge-*` | `text-bg-*` | 徽标 |
| `close` | `btn-close` | 关闭按钮 |
| `sr-only` | `visually-hidden` | 无障碍 |
| `no-gutters` | `g-0` | 栅格 |
| jQuery 插件 | 原生/Tom Select/Flatpickr | 见 6.2 |
| `fa-tachometer-alt`、`fa-sign-in`、`fa-refresh`、`fa-file-text-o`、`fa-trash-o`、`fa-pencil` | `fa-gauge-high`、`fa-right-to-bracket`、`fa-rotate`、`fa-file-lines`、`fa-trash-can`、`fa-pen` | FontAwesome 6 名称变化；未知图标回退 `fa-circle` |
| `ace-icon` / `glyphicon` | 无 | ACE 遗留类名必须清除 |

### 6.2 jQuery 插件替换

| 现有 | 用途 | 替换方案 | 风险/处理 |
|------|------|----------|-----------|
| `jquery-3.6.0.min.js` | 全部前端交互 | AdminLTE 4 原生 ES + Bootstrap 5 bundle | 共享局部视图仍有 jQuery 代码；AdminLTE 页面用皮肤重载替换，其他皮肤暂时保留 jQuery |
| `bootstrap-datetimepicker` | `dateformat` 日期/时间 | 原生 `input[type=date]` / `datetime-local`；复杂场景 Flatpickr 4.x | 现有 `dateformat` 属性需映射；`minView/startView` 能力用原生限制或 Flatpickr options |
| `bootstrap-multiselect` | 多选/筛选 | Tom Select 2.x（标签、远程、搜索）；简单场景原生 `<select multiple>` | `CubeSetting.BootstrapSelect` 开关保留兼容，但 AdminLTE 4 下改渲染 Tom Select |
| `bootstrap-switch` | `chkSwitch` 开关 | Bootstrap 5 `.form-switch` | 删除 `$(...).bootstrapSwitch()` 初始化，改用原生 input |
| 行双击跳转 | `tr.dblclick` | 原生事件委托 + `dblclick` | 注意与 checkbox/操作按钮冲突，双击仅绑定数据行 |
| 通知轮询 | 原生 fetch（现有 `_NotifyBell` 已用 fetch） | 保留并封装到 `adminlte-ui.js` | 未读数、最近列表、全部已读、SSE 升级 |

### 6.3 MVC 能力边界

| 能力 | 结论 | 说明 |
|------|------|------|
| B-05 多标签 | 不实现 | 服务端页面按 URL 切换；无标签状态 |
| C-12 表格/图表视图切换 | 不实现 | 图表固定在表格上方/弹窗，沿用 `ViewBag.Charts`/`Charts2` |
| A-03 找回密码界面 | MVC 不实现 | API 版专属；后端保留 `/Auth/ResetPassword` |
| A-04 账号激活界面 | MVC 不实现 | API 版专属 |
| A-05 MFA 登录 | MVC 不实现 | API 版专属 |
| A-06 OAuth 回跳注册 | MVC 不实现 | 仅支持已绑定账号直接登录 |
| A-07 SSO/OIDC 完整绑定 | MVC 仅入口 | 回跳与绑定细节按现有 OAuth/SSO 控制器 |
| G-03 MFA 管理 | MVC 不实现 | API 版专属；关闭账号后端有 `/Auth/CloseAccount`，界面按需接入 |
| F-03 SSE 实时流 | 轮询兜底 | MVC 默认 `/Notify/Count`；SSE 可用时升级 |
| F-04 移动端推送 | 不实现 | 无对应 MVC 页面 |
| B-10 手机深度适配 | 基础兼容 | 抽屉、单列、横滚、触控可用；不开发专用手机版 |
| I-01 / E-03 AI | 不实现 | I-01 P2 后续单独设计；E-03 已废弃并禁止恢复，系统诊断由 AI 助手承接 |
| J-01 多语言即时切换 | 服务端刷新 | Razor 按当前语言渲染；切换后整页刷新，不是 SPA 局部切换 |
| B-04 租户切换 | 整页刷新 | 调用 `Auth/SwitchTenant`，菜单/数据随租户变化 |
| J-03 令牌 | Cookie/Authorization | Razor 页面使用 Cookie 认证；API 调用走 `Authorization`，不在前端存敏感令牌 |

### 6.4 主要风险

1. **共享视图双栈**：共享 `_List_Toolbar*`、`_Form_*` 仍含 Bootstrap 3/4 类名与 jQuery 行为。若直接升级共享视图，ACE/layui 会回归；建议在 `Views/AdminLTE/` 做皮肤级重载，先并行、后收敛。
2. **iframe 壳层改造**：`CubeIndex.cshtml` 当前用 iframe 承载内容；去掉 iframe 是较大改造，涉及菜单/面包屑/登录回跳/弹窗层级。建议切片：先换资源与内容页样式，再替换壳层，最后移除 iframe；每片跑 E2E。
3. **静态资源体积**：AdminLTE 4 CSS/JS + FA6 + Tom Select + ECharts 体积增加；启用压缩、按页加载 ECharts/Tom Select，避免每个页面全量加载。
4. **暗色图表**：ECharts 主题在暗色切换时需重建；否则坐标轴/文字不可读。设计稿已调用 dispose + init。
5. **图标映射**：数据库菜单图标可能是 Element Plus / FA4 / FA5 名称；需要服务端或前端映射表，未知图标回退，避免空白。
6. **表单控件兼容**：原生 `date`/`datetime-local` 在 Safari/旧 Edge 的显示差异；Tom Select 与 Bootstrap 5 表单校验的 `is-invalid` 状态需手动同步。
7. **XSS/上传**：富文本/Markdown 只读渲染需清理；上传限制类型/大小并在服务端二次校验；文件下载不暴露物理路径。
8. **CSP**：设计稿含内联样式/脚本；生产需迁移到外部 CSS/JS，避免 `unsafe-inline`。
9. **现有缺陷**：`_List_Data.cshtml` 中 `<td class="@tdClass)">` 多一个右括号；`_Layout_Nav.cshtml` 混用 ACE 图标类；`_Layout.cshtml` 的 `@RenderSection("css")` 在样式表之前。改造时顺带修复，但不要扩大范围。
10. **回滚**：静态资源整体替换后，回滚依赖 Git 版本；发版前保留 3.1.0 资源快照或独立分支。

---

## 7. 验收清单

### 7.1 设计稿结构

- [x] 单文件、UTF-8、`lang="zh-CN"`、`meta description`、标题“AdminLTE 皮肤设计稿 - 魔方”
- [x] 顶部固定工具条：9 屏按钮 + 明暗切换 + 宽度示意（1440/2560/390）+ hash 同步；支持 `?w=390` / `?theme=dark`
- [x] 9 个 `<section class="screen" id="screen-...">`，每屏首个块为 `.spec-bar`（功能编号 + 标题 + 用途）
- [x] `:root` 令牌逐项注释；主色 #0d6efd、经典 #3c8dbc、语义色、圆角 ≤12、间距 4/8/12/16/24/32
- [x] 真实中文业务数据；无假文、待办标记或占位内容
- [x] AdminLTE 4 标记：`layout-fixed sidebar-expand-lg bg-body-tertiary`、`app-header`、`app-sidebar`、`app-main`、`app-content`、`card-outline`、`small-box`、`info-box`、`data-bs-theme`
- [x] 实现映射注释（`<!-- [C-05] ... -->`）与真实端点（`/Cube/MenuTree`、`/Notify/Count`、`/api/Admin/Index/Dashboard` 等）
- [x] 内部 hash 链接指向存在的 section；演示型动作链接为 `#`，真实 MVC/API 路由见 HTML 注释与第 5 节
- [x] 危险操作二次确认样式（删除/清空/关闭账号/删除文件/删除通知）
- [x] 无障碍：图标按钮 `aria-label`/tooltip、`aria-current`、`aria-invalid`、`focus-visible`
- [x] 响应式：≤992px 抽屉、查询折叠、表单单列、表格横滚、操作列 sticky；1440/2560 正常

### 7.2 功能覆盖

- [x] A-01 ~ A-08：密码/注册/第三方/图形验证码/语言；状态卡标注 MVC 是否实现
- [x] B-01 ~ B-09：多级菜单、高亮、折叠、菜单搜索、面包屑、用户区、铃铛、租户、状态页
- [x] C-01 ~ C-11：工具栏、批量条、查询 10 类控件、表格字段全覆盖、统计行、分页、空/加载/错误
- [x] D-01 ~ D-06：分组卡片、响应式栅格、全部控件、必填/错误/说明、未保存确认、只读详情
- [x] E-01/E-02：欢迎横幅、4 KPI、ECharts、快捷入口、系统/个人信息、最近登录、拖动/隐藏/保存提示
- [x] F-01 ~ F-03：铃铛、消息中心、偏好、轮询/SSE 降级
- [x] G-01 ~ G-03：资料、改密、绑定、第三方、MFA（API 专属）、关闭账号
- [x] H-01 ~ H-07：角色权限树、用户角色、设置 Tabs、文件管理、无 meta 降级、其它系统页
- [x] J-01 ~ J-05：词表注释、加载/空/错误/确认、401/403/429、XSS/上传提示、设计先行

### 7.3 自检结果（2026-12-03）

| 项目 | 结果 |
|------|------|
| `<section>` 开/闭 | 9 / 9 |
| 屏幕 id | 9 个，全部匹配 `screen-login / shell / list / form / workbench / notify / account / admin / status` |
| `<div>` 开/闭 | 725 / 725 |
| 行数 / 大小 | 5,276 行 / 413,892 字节（约 404 KB） |
| 假文 / 待办标记 | 0 / 0 |
| 重复 id | 0 |
| `data-bs-target` 目标 | 12 个，全部存在 |
| 内部 hash 链接 | 全部指向存在的 section |
| CDN 可访问性 | AdminLTE 4.10.4 / Bootstrap 5.3.9 / FA 6.7.2 / ECharts 6.1.0 均返回 200 |
| 视觉抽检 | 1440 登录/壳层/列表/表单/工作台/通知/个人中心/系统管理/状态页、2560 工作台、暗色工作台、390 模拟均通过人工截图检查 |
| 未验证项 | 真机 iOS/Android、Safari 原生日期控件、屏幕阅读器全流程、生产 CSP |

### 7.4 实施后验收（建议）

1. 构建：`dotnet build NewLife.Cube.AdminLTE` 全 TFM 通过。
2. 页面：登录 → 工作台 → 列表 → 表单 → 详情 → 通知 → 个人中心 → 系统管理 → 退出，逐屏对照设计稿。
3. 权限：系统管理员 / 运营主管 / 只读审计三组账号，检查菜单、按钮（0x01~0x20）与 403 页面。
4. 状态：401 回跳、403、404、429（连续登录失败）、500（模拟异常）、空/加载/错误。
5. 响应式：1440 / 2560 / 390 模拟 + 真机（Chrome DevTools 设备模拟）检查抽屉、单列、表格横滚。
6. 暗色：切换后卡片、表格、表单、ECharts、Toast、模态框均正常；刷新后保持。
7. 兼容：ACE / layui / 其他皮肤不受 AdminLTE 4 迁移影响（共享视图未被直接修改）。
8. 安全：富文本/Markdown XSS、上传类型/大小、文件下载权限、CSRF token、密码不回显。

---

（完）
