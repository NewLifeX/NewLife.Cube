# LayuiAdmin 皮肤设计说明

> 版本：v1.0 | 日期：2026-12-03
> 设计稿：[LayuiAdmin-设计稿.html](LayuiAdmin-设计稿.html)
> 依据：[设计稿 README](../README.md)、[皮肤功能清单](../../皮肤功能清单.md)、[皮肤设计规范](../../皮肤设计规范.md)

## 1. 概述

**一句话**：这是魔方 LayuiAdmin 皮肤（MVC 服务端渲染）的九屏可交互设计稿，按 Layui 2.13.9 的真实类名与视觉语言绘制，作为后续皮肤改造的规格基线。

**定位**：

- 技术栈：Layui 2.13.9 + FontAwesome 6.7.2 + ECharts 6.1.0，Razor 页面，无 SPA 路由。
- 范围：登录与账号、壳层与导航、列表页、表单与详情、工作台、通知、个人中心与安全、系统管理、状态页，共 9 屏。
- 覆盖《皮肤功能清单》中的 53 个功能编号：A-01~A-08、B-01~B-09、C-01~C-11、D-01~D-06、E-01~E-02、F-01~F-03、G-01~G-03、H-01~H-07、J-01~J-04。其中 SPA 专属项（B-05 多标签、C-12 图表切换、F-03 SSE 等）在稿中明确标注不实现，仅作为编号对照保留。

**视觉方向**：Layui 2.9+ 的现代简约。主色 `#16baaa`；深色侧栏 `#20222a`；圆角令牌为 4 / 6 / 8 / 12（微型标签使用更小值，圆形头像用 50%）；表格行高 38px；控件高 34px；按钮以描边为主，只有主操作和危险操作使用实心色；卡片以浅边框为主、阴影极轻。

**关键取舍**：

| 决策 | 选择 | 理由 |
|------|------|------|
| 侧栏配色 | 深色 `#20222a` | 与 LayuiAdmin 原生视觉一致，迁移成本最低；浅色侧栏保留为后续令牌切换，不在本稿实施 |
| 宽度示意 | 1440 / 2560 / 390 三档 | 1440 校验常规桌面，2560 校验 2K 内容宽度，390 校验手机抽屉与单列表单 |
| 表格实现 | 静态 HTML + `layui-table` 样式 | 设计稿即规格；真实列表仍用 `table.init` + `soulTable`，样式迁移到单元格模板与皮肤 CSS |
| 暗色主题 | 自建 `[data-theme=dark]` 令牌 + layui 组件覆盖 | layui@2.13.9 的 npm dist 没有暗色 CSS，官方路径 HEAD 为 404（见 §2） |
| 多标签 | 不做 | MVC 服务端渲染不适用，明确不实现 B-05 |
| 图表视图切换 | 不做 | MVC 列表图表在表格上下展示，不实现 C-12 的表格/图表切换 |
| 表单进入方式 | 独立 Razor 页面 | 与现有 `AddForm/EditForm/Detail` 一致；同屏右侧展示只读详情 |

**不做什么**（与 MVC 定位一致）：

- 不实现短信/邮箱验证码登录、找回密码、账号激活、MFA 登录、OAuth 回跳注册（A-03~A-06），以及 A-07 的绑定/回跳注册分支；SSO 登录入口保留。登录屏以状态卡标注“API 版专属，本项目不实现”。
- 不实现 MFA 管理（G-03）与移动端推送（F-04）。
- 不实现 SSE 实时流（F-03）；铃铛与消息中心使用 60 秒轮询。
- 不实现多标签（B-05）、列表图表视图切换（C-12）、AI 助手（I-01）。

## 2. 技术栈与版本

| 资源 | 当前实现 | 设计稿采用 | 说明 |
|------|----------|------------|------|
| Layui | 2.8.12（`NewLife.Cube.LayuiAdmin/wwwroot/layui/layui.js`） | **2.13.9** | 固定版本 CDN，避免 latest 漂移 |
| FontAwesome | 现有页面少量使用 | **6.7.2** | 第三方品牌图标（GitHub/微信/钉钉）与少量功能图标 |
| ECharts | 工作台可能已有引用 | **6.1.0** | 仅工作台性能曲线；列表不提供图表视图切换 |
| 服务端 | ASP.NET Core MVC（`net6.0`~`net11.0`） | 不变 | Razor 视图 + `EntityController<T>` |
| 目标浏览器 | — | Chrome / Edge 120+ | 使用容器查询（Chrome 105+）、`color-mix`、`focus-visible` |

**CDN（固定版本）**：

```text
https://cdn.jsdelivr.net/npm/layui@2.13.9/dist/css/layui.css
https://cdn.jsdelivr.net/npm/layui@2.13.9/dist/layui.js
https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/css/all.min.css
https://cdn.jsdelivr.net/npm/echarts@6.1.0/dist/echarts.min.js
```

**暗色主题校验（2026-12-03 实测）**：

| 地址 | HEAD 结果 | 结论 |
|------|-----------|------|
| `.../layui@2.13.9/dist/css/layui.css` | 200 | 可用 |
| `.../layui@2.13.9/dist/layui.js` | 200 | 可用 |
| `.../layui@2.13.9/dist/css/layui-theme-dark.css` | **404** | npm dist 不含官方暗色 CSS |
| `.../@fortawesome/fontawesome-free@6.7.2/css/all.min.css` | 200 | 可用 |
| `.../echarts@6.1.0/dist/echarts.min.js` | 200 | 可用 |

补充核验：

- Layui 2.9+ 的主题/暗色能力以 `layui-theme-dark` 模块形式提供；2.13.9 的 npm dist 未包含该 CSS，本稿按同一语义自建令牌，不改变 layui 组件类名。
- jsDelivr 的 `layui@2.13.9` 文件清单只有 13 个文件：`dist/css/layui.css`、`dist/layui.js`、字体与许可证/说明，没有任何 `layui-theme-dark` 文件。
- `layui.css` 中只存在局部的 `.layui-code-theme-dark`，没有全局 `[data-theme]` 规则，也没有一组可供换肤的 CSS 变量。
- 因此本稿在皮肤层定义全套设计令牌，并用 `[data-theme="dark"]` 覆盖 layui 的卡片、表格、输入框、下拉、分页、弹层等关键色值；若后续官方发布可直接引用的暗色样式，可整体替换本节的覆盖段。

**2.8.12 → 2.13.9 升级要点**：

1. `wwwroot/layui` 整体替换为 2.13.9，保留旧版本目录作为回退，不覆盖业务扩展模块。
2. 保留 `layui.config({ base: '../../../' }).extend({ index: '../../../lib/index' })` 与 `layui.use([...])` 的加载方式，逐个验证 `xmSelect`、`soulTable`、`treeTable`、`excel`、`tagsInput`、`cron`、`notice` 等扩展与 2.13.9 的兼容性。
3. 现有 `_Layout.cshtml` 的暗色逻辑会 `layui.link('/layui/css/modules/layui-theme-dark/layui-theme-dark.css')`；该路径在 2.13.9 的 dist 中不存在，迁移时必须改为本稿的 `[data-theme]` 令牌方案，或升级为官方新的暗色模块。
4. 逐项回归 `table`、`treeTable`、`dropdown`、`laydate`、`form`、`upload`、`layer`、`laypage` 的 API 与 DOM 类名；以 layui 官方升级说明为准，不凭旧版本经验直接改。
5. 现有 `_Layout.cshtml` 依赖 jQuery 2.1.3；2.13.9 仍内置 `layui.jquery`，迁移时优先统一到 `layui.$`，避免双份 jQuery。
6. 升级后先跑「登录 → 壳层 → 列表 → 表单」四条主链路，再按本稿逐屏替换视觉。

## 3. 设计令牌

令牌定义在设计稿 `:root` 中，逐项注释；落地时迁移到 `wwwroot/style/admin.css`（或皮肤级 `layuiadmin.css`），不要写进 `layui.css`，避免升级覆盖。

### 3.1 亮色令牌

| 类别 | 令牌 | 取值 | 用途 |
|------|------|------|------|
| 品牌 | `--brand` | `#16baaa` | 主按钮、链接、选中态、焦点环 |
| 品牌 | `--brand-hover` / `--brand-active` | `#12a496` / `#0f8c80` | 悬停 / 按下 |
| 品牌 | `--brand-weak` / `--brand-weak-2` | `#e6f8f6` / `#c9f0eb` | 浅底 / 描边 |
| 语义 | `--success` / `--warning` / `--danger` / `--info` | `#16b777` / `#ff8b00` / `#ff5722` / `#1e9fff` | 只表达对应语义 |
| 辅助 | `--violet` | `#7c6cf0` | 租户、审批、图表第三序列 |
| 中性 | `--bg-page` / `--bg-card` / `--bg-hover` | `#f4f6f8` / `#ffffff` / `#f7f9fa` | 页面 / 卡片 / 悬停 |
| 中性 | `--border` / `--border-strong` | `#e6e8ea` / `#d7dbdf` | 常规 / 强边框 |
| 文字 | `--text-1` / `--text-2` / `--text-3` | `#1f2329` / `#5f6670` / `#8f959e` | 主 / 次 / 弱 |
| 侧栏 | `--sidebar-bg` / `--sidebar-bg-deep` | `#20222a` / `#17191f` | 侧栏 / Logo 深底 |
| 侧栏 | `--sidebar-text` / `--sidebar-text-2` | `#b7bcc5` / `#8d939d` | 一级 / 二级文字 |
| 侧栏 | `--sidebar-active` | `#16baaa` | 当前菜单 |
| 字体 | `--font-sans` | `"PingFang SC", "Microsoft YaHei", system-ui, ...` | 界面正文 |
| 字体 | `--font-mono` | `"JetBrains Mono", Consolas, ...` | 金额、编号、代码 |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-caption` | `20 / 16 / 14 / 12px` | 页面 / 卡片 / 正文 / 辅助 |
| 间距 | `--sp-1` ~ `--sp-6` | `4 / 8 / 12 / 16 / 24 / 32px` | 统一节奏 |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` / `--radius-pill` | `4 / 6 / 8 / 12px` | 控件 / 卡片 / 弹层 / 胶囊 |
| 阴影 | `--shadow-card` / `--shadow-pop` / `--shadow-brand` | 极轻卡片 / 浮层 / 品牌按钮 | 描边优先，阴影克制 |
| 尺寸 | `--control-h` | `34px` | 输入框、按钮、下拉 |
| 尺寸 | `--row-h` | `38px` | 表格行高 |
| 尺寸 | `--side-w` / `--side-w-collapsed` | `220px` / `64px` | 侧栏展开 / 折叠 |
| 尺寸 | `--bar-h` | `56px` | 设计稿工具条 / 顶栏 |

### 3.2 暗色令牌

| 令牌 | 暗色取值 | 说明 |
|------|----------|------|
| `--bg-page` | `#121417` | 页面底 |
| `--bg-card` | `#1b1e23` | 卡片、输入框、下拉 |
| `--bg-hover` | `#23272e` | 表头、悬停行、下拉项 |
| `--bg-striped` | `#1f2228` | 斑马纹 |
| `--border` / `--border-strong` | `#2b3038` / `#3a404a` | 边框 |
| `--text-1` / `--text-2` / `--text-3` | `#e7e9ec` / `#a7aeb8` / `#7a828d` | 文字层级 |
| `--brand` | `#1fc9b8` | 暗色下提亮，保证对比度 |
| `--sidebar-bg` | `#17191f` | 侧栏 |
| `--warning` / `--danger` / `--info` | `#ffb454` / `#ff7a5c` / `#57b6ff` | 语义色提亮 |

暗色实现规则：

1. 所有自定义组件只引用令牌，不写死亮色值。
2. layui 组件（`.layui-card`、`.layui-table`、`.layui-input`、`.layui-form-select dl`、`.layui-laypage`、`.layui-layer`）统一在 `[data-theme="dark"]` 下覆盖背景、边框、文字。
3. 图表在主题切换后重新 `setOption`，坐标轴/图例颜色从 CSS 变量读取。
4. 暗色不做纯黑，页面 `#121417`、卡片 `#1b1e23`，保留层次。

## 4. 九屏说明

| 屏 | 锚点 | 功能编号 | 核心内容 |
|----|------|----------|----------|
| 登录与账号 | `#screen-login` | A-01~A-08、J-01 | 左品牌 + 右登录卡；密码/验证码/第三方/语言；注册、找回、激活、MFA 状态卡 |
| 壳层与导航 | `#screen-shell` | B-01~B-09、J-02 | 深色侧栏、多级菜单、折叠/抽屉、面包屑、菜单搜索、用户下拉、通知铃铛、租户切换 |
| 列表页 | `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏、批量条、查询区、全 ItemType 表格、统计行、分页、空/加载/错误 |
| 表单与详情 | `#screen-form` | D-01~D-06、J-02 | 分组卡片 + 三列栅格 + 全部控件 + 校验 + 未保存确认 + 同屏只读详情 |
| 工作台 | `#screen-workbench` | E-01、E-02 | 欢迎横幅、KPI、性能曲线、快捷入口、待办、最近登录、服务器/个人信息、布局保存 |
| 通知 | `#screen-notify` | F-01~F-03、J-02 | 铃铛下拉、消息中心、分类/筛选/已读/删除、通知偏好；SSE 标注 API 版专属 |
| 个人中心与安全 | `#screen-account` | G-01~G-03、J-02 | 个人资料、登录信息、改密、绑定/换绑、第三方绑定、MFA、关闭账号 |
| 系统管理 | `#screen-admin` | H-01~H-07 | 角色权限树、用户角色分配、设置中心 Tabs、文件管理、无视图降级 |
| 状态页 | `#screen-status` | B-08、J-02、J-03 | 401/403/404、加载、错误重试、空态、危险确认、操作反馈 |

### 4.1 登录与账号

- 左侧品牌区展示系统名称、三条能力说明、运行数据（1,286 用户 / 32 模块 / 99.98% 可用性）与版权；右侧为 `layui-card` 登录卡。
- 密码登录：账号、密码（可显隐）、图形验证码（按配置显示）、记住账号、忘记密码（标注 API 版专属）、登录按钮。
- 注册 Tab：用户名、显示名、手机、邮箱、密码、确认密码、条款；注册成功后按后端开关提示激活。
- 第三方登录：GitHub / 微信 / 钉钉 / 企业微信，统一走 `/Sso/Login?name=...`；回跳已绑定直接登录。
- 找回密码、账号激活、MFA 二次验证放在登录卡下方，以流程状态卡展示，并标注“API 版专属，本项目不实现”。
- 语言切换在登录卡右上角；文案走词表，切换后更新 `html lang` 与 `Accept-Language`。
- 密码加密：`challengeRequired` 或 `AllowPlainPassword=false` 时先 `GET /Admin/User/GetLoginKey` 取 `challengeId` + RSA 公钥，前端不自行实现加密算法。

### 4.2 壳层与导航

- 左侧深色 `layui-side` + `layui-nav-tree`，菜单覆盖工作台、系统管理、日志中心、消息通知、文件管理、数据中间件、系统监控；支持三级菜单、图标、当前高亮与父级展开。
- 顶栏：折叠按钮、刷新、菜单搜索（名称/全拼/首字母，`Ctrl+K`）、通知铃铛（未读角标）、租户切换、语言、用户下拉。
- 面包屑：首页 / 系统管理 / 用户管理；最后一级为当前页。
- 折叠态：侧栏收至 64px，只保留图标；窄屏（≤992px）自动变为抽屉 + 遮罩。
- 用户下拉：个人资料、修改密码、第三方绑定、租户设置、退出登录。
- 租户切换：仅 `CubeSetting.EnableTenant=true` 时显示；列表来自 `Auth/Info` 的 `tenants[]`，切换后刷新页面。
- MVC 不提供多标签；菜单由后端按角色过滤（父级与子级同时过滤），图标兼容 Element Plus 名称与 FontAwesome。

### 4.3 列表页

- 工具栏：新增、导入、导出、刷新、列设置、高级、导出全部；按钮按权限位显隐（0x01/0x02/0x04/0x08/0x10/0x20）。
- 批量条：选中后显示数量与订单号，提供批量启用/停用/删除/取消选择；删除二次确认。
- 查询区：关键字、布尔单选、枚举多选、数据源单选、日期区间、数值区间、地区级联、LOV、负责人、是否开票、来源、标签；条件多可折叠，支持重置。
- 控件判定顺序：`lovCode`/`dataSource` 优先于数值类型；有数据源的整型字段必须渲染下拉，不能落成数字区间。
- 表格覆盖全部 ItemType：超链接订单号、Map/LOV 客户、枚举状态（彩色文字）、布尔加急、金额/折扣/时长、日期时间、地区路径、附件下载、大文本省略、富文本/Markdown/Json 内容、Json 标签、颜色块、图标、负责人、操作列。
- 行底色：超期未付款行使用 `row-danger`，待付款行使用 `row-warning`；状态文字按语义着色。
- 统计行与表格同列格式：总计、客户数、待付款数、金额合计、平均折扣、平均时长、最早/最晚日期、地区分布、附件数、备注数、大客户数、负责人数。
- 分页：总数、页码、每页条数、跳页；表格横向滚动，不压缩列头。
- 同屏给出空态、加载（骨架 + spinner）、错误（原因 + 重试）三种状态。

### 4.4 表单与详情

- 五个分组卡片：基本信息、金额与时效、收货地区与地址、附件与内容、权限与展示。
- 三列栅格（`layui-col` 语义的自定义 `form-grid`）；窄屏 992px 单列，大文本/富文本/Markdown/Json 始终整行。
- 控件覆盖：单行文本、大文本、布尔开关、数字/金额/百分比、日期/日期时间、下拉、单选、多选标签、密码、LOV、地区四级级联、时长（天/时/分）、文件上传、图片上传与预览、富文本、Markdown 分栏、Json 代码编辑器、颜色、图标、树选择、标签、可见范围。
- 必填红星、字段说明、就地错误（手机号格式错误、Json 第 8 行缺少结束引号）；后端 `code=-2` 时按 `fieldErrors` 定位控件。
- 未保存确认：顶部提示条 + 取消时的二次确认；保存成功/失败均有反馈。
- 底部操作栏：保存、保存并继续、取消、最后保存信息。
- 同屏右侧只读详情：订单摘要、金额、客户/联系人/支付/时间/地址/创建人/更新时间、流转时间线、字段说明；详情页复用同一分组，以纯文本展示。

### 4.5 工作台

- 欢迎横幅：问候、日期、系统状态、连续运行天数、待办数、上次登录；操作按钮“查看系统监控/新增用户”。
- KPI：用户总数、今日登录、在线用户、24h 日志、24h 异常、CPU/内存。
- 性能曲线：ECharts 折线 + 面积，近 24 小时 CPU / 内存；数据来自 `GET /Admin/Index/MonitorData`，前端只追加 `xs`/`series`。
- 快捷入口：新增用户、角色权限、操作日志、文件管理、消息中心、系统设置、服务器信息、模型表；过滤 `~` 根菜单。
- 辅助卡：待办事项、最近登录、服务器信息、个人信息、近 7 天日志量、消息与公告。
- 卡片布局：拖动排序、隐藏/恢复、保存/重置；MVC 版按用户保存到 `Parameter` 表（`Widget.Layout` / `Widget.Enable`）。
- 角色过滤：系统角色可见系统监控卡片，普通用户仅保留个人登录、待办与消息卡片。

### 4.6 通知

- 铃铛下拉：未读数、最近 8 条未读、条目展开、3 秒后自动标记已读、全部已读、查看全部。
- 消息中心：分类（全部/未读/系统公告/审批提醒/业务通知/安全告警/租户通知）、关键字、时间范围、已读状态、全部已读、删除、分页。
- 通知偏好：站内信、邮件、短信（API 版专属）、浏览器桌面通知、免打扰时段、订阅分类。
- 数据来源：`/Admin/NotificationRecord/NotifyCount`、`NotifyRecent`、`NotifyMarkRead`、`NotifyMarkAllRead`；MVC 版 60 秒轮询，SSE 为 API 版专属（`/Notify/StreamTicket` + `/Notify/Stream`）。
- 安全：正文渲染前转义 HTML；已读使用 POST；个人消息仅本人、广播消息系统管理员可见。

### 4.7 个人中心与安全

- 个人头卡：头像、显示名、角色、在线状态、登录次数、最后登录、最后登录 IP、注册时间。
- 个人资料：账号（禁用）、显示名、性别、手机、邮件、代码、部门、地区、头像上传、角色、个人简介；保存/取消。
- 安全设置：修改密码（旧密码 + 新密码 + 强度条 + 确认）、绑定/换绑手机与邮箱、MFA 状态（API 版专属）、登录设备列表与下线。
- 第三方绑定：GitHub / 微信 / 钉钉 / 企业微信；已绑定可解绑，未绑定走 `/Sso/Login?name=...`；OAuth 回跳注册标注 API 版专属。
- 右侧：账号安全评分、最近安全事件、关闭账号危险区（二次确认）。
- MVC 版复用 `/Admin/User/Info`、`ChangePassword`、`Binds`、`CloseAccount` 与 `_User_Nav.cshtml`。

### 4.8 系统管理

- 角色权限：角色选择、全选/展开、权限树（菜单/授权/操作权限）、父级联动、权限位（0x01~0x20）、保存；内嵌于角色编辑页。
- 用户角色：左侧用户搜索与列表，右侧主角色、角色组、数据范围（全部/本部门/本人）、租户、保存。
- 设置中心：左侧 5 个配置页（基本设置/系统设置/数据中间件/魔方设置/OAuth 设置），右侧按 `DataField` 分组渲染；布尔开关、枚举下拉、日期选择器。
- 文件管理：路径面包屑、容量条、上传/新建文件夹/下载/压缩/解压/复制/移动/删除、文件表格、分页；仅 `CubeSetting.EnableFileManager=true` 时显示。
- 无视图降级：控制器已注册但无皮肤/默认视图时显示说明页（原因、路由、返回工作台/查看日志/复制路由），不白屏、不 404。

### 4.9 状态页

- 401：登录过期，5 秒倒计时后跳登录页，可立即登录。
- 403：无权限，显示所需权限位（如修改 0x04），返回工作台或切换账号。
- 404：页面不存在，返回工作台或搜索菜单。
- 加载：骨架屏 + spinner，超过 8 秒提示“加载较慢，可重试”。
- 错误：500/超时，显示原因、TraceId、重试与查看日志。
- 空态：暂无待办，提供消息中心/返回工作台。
- 危险确认：删除订单、清空表（输入表名）、删除全部（当前查询）；统一 layui layer 风格。
- 反馈：成功/失败/加载/字段错误四类提示；错误信息不暴露路径与堆栈。

## 5. 落地映射

### 5.1 真实视图文件

> 路径约定：未注明项目前缀的视图位于 `NewLife.Cube.LayuiAdmin`；`Views/Shared/*` 与 `Areas/Admin/Views/Index/Dashboard.cshtml` 位于 `NewLife.CubeNC`。

| 屏 | 真实视图 / 组件 | 端点 / 说明 |
|----|------------------|-------------|
| 登录 | `Areas/Admin/Views/User_LayuiAdmin/Login.cshtml` | `GET/POST /Admin/User/Login`、`GET /Admin/User/GetLoginKey`、`POST /Admin/User/Register`、`/Admin/User/Logout`、`/Sso/Login?name=...` |
| 壳层 | `Views/LayuiAdmin/_Layout.cshtml`、`_Layout_Header.cshtml`、`_Layout_Header_Menu.cshtml`、`_Layout_Left_Menu.cshtml`、`_Layout_Left_Menu_Item1/2.cshtml` | `/Admin/Index`、`/Admin/Menu/ListTree`、`/Admin/User/Info`、`/Admin/User/TenantSetting` |
| 壳层（共享） | `NewLife.CubeNC/Views/Shared/_MenuSearch.cshtml`、`_NotifyBell.cshtml` | 菜单搜索、铃铛与未读数轮询 |
| 列表 | `Views/LayuiAdmin/List.cshtml`、`_List_Serch.cshtml`、`_List_Toolbar.cshtml`、`_List_Pager.cshtml`、`_List_Data_Item.cshtml` | 当前实体控制器的 `ExportExcel/ExportCsv/ExportJson/ExportXml/ExportZip`、`ImportFile`、`DeleteSelect`、`DeleteAll`、`Develop?act=...` |
| 列表（共享） | `Views/Shared/_List_Toolbar_Adv.cshtml`、`_List_Data_Stat.cshtml`、`_List_Toolbar_Batch.cshtml` | 高级菜单、统计行、批量条 |
| 表单 | `Views/LayuiAdmin/AddForm.cshtml`、`EditForm.cshtml`、`Detail.cshtml`、`_Form_Group.cshtml`、`_Form_Type_*.cshtml`、`_Form_Footer.cshtml`、`ObjectForm.cshtml` | `POST /Admin/{Controller}/Add|Edit`、`GET /Admin/{Controller}/Detail/{id}` |
| 工作台 | `Areas/Admin/Views/Index/Dashboard.cshtml`、`Areas/Admin/Views/Index_LayuiAdmin/CubeIndex.cshtml` | `/Admin/Index/Dashboard`、`MonitorData`、`SaveOrder`、`HideWidget`、`ResetLayout` |
| 通知 | `Views/Shared/_NotifyBell.cshtml`、`NotificationRecordController`（列表复用通用 `List.cshtml`） | `/Admin/NotificationRecord`、`NotifyCount`、`NotifyRecent`、`NotifyMarkRead`、`NotifyMarkAllRead` |
| 个人中心 | `Areas/Admin/Views/User_LayuiAdmin/Info.cshtml`、`ChangePassword.cshtml`、`Binds.cshtml`、`_User_Nav.cshtml` | `/Admin/User/Info`、`ChangePassword`、`Binds`、`CloseAccount` |
| 系统管理 | `Areas/Admin/Views/Role_LayuiAdmin/_Form_SetPermission.cshtml`、`_Form_Body.cshtml`、`ObjectForm.cshtml`、`_Object_Config_Nav.cshtml`、`File_layui/Index.cshtml` | `/Admin/Role/Edit/{id}`、`/Admin/User/Edit/{id}`、`/Admin/Core/Index`、`/Admin/Sys/Index`、`/Admin/XCode/Index`、`/Admin/Cube/Index`、`/Admin/OAuthConfig/Index`、`/Admin/File/*` |
| 状态 | `Views/LayuiAdmin/NoPermission.cshtml`、`Error.cshtml` | `EntityAuthorizeAttribute.NoPermission`、登录重定向 |

### 5.2 逐屏落地顺序

1. **令牌与壳层**：先把 §3 令牌落到皮肤 CSS，替换 `_Layout.cshtml` / `_Layout_Header.cshtml` / `_Layout_Left_Menu*` 的硬编码色值，完成暗色与折叠态。
2. **登录**：清理 `Login.cshtml` 中残留的 Bootstrap/Metronic 标记，统一 layui 标记；接入 `GetLoginKey` 与图形验证码开关。
3. **列表**：在现有 `table.init` + `soulTable` 基础上迁移工具栏、查询区、列设置、批量条、统计行；新增查询控件所需 Biz `Search` 方法。
4. **表单**：把 `_Form_Group` 从单列 `layui-form-item` 改为分组卡片 + 三列栅格；补地区级联、时长、颜色、图标、Json、Markdown 控件。
5. **工作台**：按 Widget 类型映射 KPI/Chart/Content/Html/Kv；接入 `SaveOrder/HideWidget/ResetLayout`。
6. **通知/个人中心/系统管理/状态页**：按 §4 逐屏替换；文件管理受 `EnableFileManager` 控制，租户区受 `EnableTenant` 控制。
7. **回归**：每屏完成后记录功能编号与证据，更新《皮肤功能清单》自查表。

## 6. 迁移与风险

### 6.1 升级步骤

1. 备份当前 `wwwroot/layui` 与 `wwwroot/style/admin.css`。
2. 将 Layui 2.13.9 的 `dist/css/layui.css`、`dist/layui.js`、`dist/font/*` 复制到 `wwwroot/layui`；旧版保留在 `wwwroot/layui-2.8.12` 作为回退。
3. 在皮肤 CSS 中新增 §3 令牌与 §3.2 暗色覆盖，不改 `layui.css`。
4. 删除 `_Layout.cshtml` 中指向 `layui-theme-dark.css` 的 `layui.link`，改为在 `html` 上切换 `data-theme`。
5. 逐个验证扩展模块：`xmSelect`、`soulTable`、`treeTable`、`excel`、`tagsInput`、`cron`、`notice`、`index`；不兼容的模块固定旧版或替换。
6. 按 §5.2 顺序替换视图；每屏跑一次登录 → 列表 → 表单主链路。
7. 全量回归：登录、菜单权限、列表增删改查、导入导出、文件管理、通知、个人中心、暗色/宽度切换。

### 6.2 风险清单

| 风险 | 影响 | 缓解 |
|------|------|------|
| CDN 不可用/内网离线 | 设计稿与页面样式丢失 | 正式环境把 Layui/FA/ECharts 落到 `wwwroot`，不使用 CDN |
| 2.13.9 dist 无暗色 CSS | 现有 `layui.link` 404，暗色失效 | 使用本稿 `[data-theme]` 令牌；后续官方发布再替换 |
| 扩展模块与 2.13.9 不兼容 | 列表筛选、树表、导入导出异常 | 固定模块版本；升级前做扩展冒烟；必要时保留 2.8.12 运行时 |
| 图标名称差异 | 菜单/按钮图标空白 | 建立 Element Plus → Layui/FA 映射；本稿已逐项校验图标类存在 |
| layui 组件硬编码色值 | 暗色下局部亮块 | 维护 §3.2 覆盖清单；优先使用令牌；视觉回归截图 |
| 动态表格单元格 | 皮肤 CSS 进不到 `table.init` 生成的 DOM | 使用 `templet` + 单元格 class；或改用 `soulTable` 的列样式钩子 |
| 现有登录页残留 Bootstrap/Metronic 类 | 样式冲突、体积浪费 | 清理未使用分支，只保留 Razor + layui 标记 |
| 现有 `_List_Serch` 查询控件不足 | C-02 无法覆盖全部类型 | 在实体 Biz 增加 `Search` 重载；按 `dataSource`/`lovCode` 渲染 |
| 现有 `_Form_Group` 无栅格 | D-01 分组与三列布局无法实现 | 重写为分组卡片 + `form-grid`；保留 `EntityField` 渲染链路 |
| 容器查询兼容性 | 旧浏览器窄屏不切换 | 目标 Chrome/Edge 120+；必要时补 `@media` 回退 |
| 多租户/文件管理开关 | 未开启时出现空入口 | 按 `EnableTenant`/`EnableFileManager` 条件渲染 |

### 6.3 明确不实现（MVC 定位）

- B-05 多标签；C-12 列表图表视图切换；F-03 SSE 实时流；F-04 移动端推送。
- A-03 找回密码、A-04 账号激活、A-05 MFA 登录、A-06 OAuth 回跳注册、A-07 SSO 的注册分支（SSO 登录入口保留）。
- G-03 MFA 管理；I-01 AI 助手。
- 分享/同步、生成列表/表单/搜索/批量页、视图解析诊断等 Razor 专属或已废弃能力不在本稿范围。

## 7. 验收清单

### 7.1 设计稿自检（2026-12-03）

| 检查项 | 结果 |
|--------|------|
| `<section>` / `</section>` | 9 / 9 |
| 屏 `id` | 9 个，分别为 `screen-login`、`screen-shell`、`screen-list`、`screen-form`、`screen-workbench`、`screen-notify`、`screen-account`、`screen-admin`、`screen-status` |
| `.spec-bar` | 9 个，均含功能编号 + 标题 + 用途 |
| 重复 `id` | 0 |
| 行数 / 大小 | 5,135 行 / 385.6 KB |
| 填充文本 / 待办标记 | 0 / 0 |
| `href="#"` / `javascript:` | 0 / 0 |
| 唯一链接（含屏内锚点） | 102 个 |
| 标签闭合 | 0 错误、0 未闭合 |
| CDN 资源 | Layui CSS/JS、FA、ECharts HEAD 200；官方暗色 CSS HEAD 404（已按手写令牌处理） |
| 图标类 | 逐项校验 Layui 2.13.9 CSS，缺失项已改为 FontAwesome（`fa-language`、`fa-grip-vertical`、`fa-file-excel`、`fa-file-zipper`、`fa-truck-fast` 等） |
| 明暗切换 | 工具条按钮切换 `data-theme`，图表同步重绘 |
| 宽度示意 | 1440 / 2560 / 390，切屏同步 `location.hash` |
| 视觉抽查 | 1440×1000 登录、壳层、列表、表单、工作台、通知、个人中心、系统管理、状态页；暗色工作台/状态页；950 宽度登录堆叠 |

### 7.2 功能编号对照

**P0（必须）**：

- [ ] A-01 登录页与能力开关
- [ ] A-02 注册页
- [ ] A-08 退出登录
- [ ] B-01 布局与多级菜单
- [ ] B-02 菜单权限/图标/高亮/面包屑
- [ ] B-03 用户信息区
- [ ] B-08 403/404/加载页
- [ ] C-01 列表页框架
- [ ] C-02 搜索区
- [ ] C-03 表格 ItemType/超链接
- [ ] C-05 工具栏
- [ ] C-06 导出多格式
- [ ] C-07 导入自动识别
- [ ] C-08 删除选中/删除全部
- [ ] C-10 操作列/批量条
- [ ] D-01 表单/详情框架
- [ ] D-02 基础控件
- [ ] D-04 校验/只读/说明/保存反馈
- [ ] D-06 单对象配置页
- [ ] J-03 401/403/429 与令牌安全
- [ ] J-05 UI/UX 设计先行

**P1（完整）**：B-06 菜单搜索、B-07 主题/语言、B-09 响应式、C-04 列设置、C-11 统计行、D-03 完整 ItemType、D-05 附件、E-01 工作台、E-02 卡片布局、F-01 铃铛、F-02 消息中心、G-01 个人中心、G-02 改密/绑定、H-01 通用实体页、H-02 权限树、H-03 角色分配、H-04 设置中心、H-07 降级、J-01 多语言、J-02 体验、J-04 XSS/上传限制。

**P2（增强）**：B-10 手机深度适配、C-09 清空表/备份、H-05 文件管理、H-06 数据库/模型/作业/通知发送。

**按配置（CFG）**：A-03~A-07、B-04 租户、G-03 MFA（MVC 不实现项已在设计稿标注）。

### 7.3 手工冒烟路径

1. 打开设计稿 → 登录屏：确认左品牌 + 右卡片、验证码、第三方、注册 Tab、状态卡。
2. 切「壳层与导航」：折叠侧栏、窄屏抽屉、菜单搜索、用户下拉、铃铛角标、租户切换。
3. 切「列表页」：查询条件、列设置、高级菜单、批量条、表格横滚、统计行、分页、三种状态。
4. 切「表单与详情」：三列 → 窄屏单列、全部控件、错误提示、底部操作栏、右侧只读详情。
5. 切「工作台」：KPI、ECharts 曲线、快捷入口、待办/最近登录/服务器信息、布局按钮。
6. 切「通知」：铃铛下拉、分类、筛选、已读/删除、偏好、SSE 标注。
7. 切「个人中心」：资料、改密、绑定、MFA 标注、关闭账号二次确认。
8. 切「系统管理」：权限树、角色分配、设置 Tabs、文件管理、降级说明。
9. 切「状态页」：403/404/加载/错误/401/空态、危险确认、操作反馈。
10. 切明暗主题、1440/2560/390 宽度，确认无破版；刷新后 hash 保持当前屏。

### 7.4 后续

- 本稿为规格，不代表代码已完成；落地时按 §5.2 逐屏替换，完成后在《皮肤功能清单》自查表记录编号与证据。
- 设计稿与实现冲突时，先改设计稿再改代码，避免规格漂移。
- 发版前按仓库规范补齐依赖升级、构建、测试与 E2E；本设计稿不修改 `ChangeLog.md`、版本号与 `PackageReleaseNotes`。

---

（完）
