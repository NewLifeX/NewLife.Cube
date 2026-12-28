# ACE 皮肤补充设计说明

> 配套设计稿：[ACE-补充设计稿.html](ACE-补充设计稿.html)
> 版本：v2.0 ｜ 状态：壳层、多标签、通知中心、文件目录树、权限保存条、状态页、加载/空态与设置中心页签已实现；通知偏好、MFA、验证码换绑属 API 版专属
> 基线：[设计稿 README](../README.md)、[皮肤功能清单](../../皮肤功能清单.md)、[皮肤设计规范](../../皮肤设计规范.md)
> 适用：MVC 版魔方 `NewLife.CubeNC` 的 ACE 主题（生产参考 https://sso.newlifex.com）

---

## 1. 概述与覆盖范围

ACE 是 CubeNC 的默认皮肤。登录、列表、表单、工作台、用户信息已有专项设计稿，本稿只补其余 5 屏：壳层与导航、通知、个人中心与安全、系统管理、状态页。

| 屏幕 | 锚点 | 功能编号 | 状态 |
|------|------|----------|------|
| 登录与账号 | `#screen-login` | A-01 ~ A-08、J-01 | 已有：[登录页-MVC版.html](../../登录页-MVC版.html) |
| **壳层与导航** | `#screen-shell` | B-01/B-02/B-03/B-04/B-06/B-07/B-09、J-02 | **本稿** |
| 列表页 | `#screen-list` | C-01 ~ C-11、J-02/J-04 | 已有：[ACE-列表页.html](../../ACE-列表页.html) |
| 表单与详情 | `#screen-form` | D-01 ~ D-06、J-02 | 已有：[ACE-表单页.html](../../ACE-表单页.html) |
| 工作台 | `#screen-workbench` | E-01、E-02 | 已有：[工作台.html](../../工作台.html) |
| **通知** | `#screen-notify` | F-01、F-02、J-02 | **本稿** |
| **个人中心与安全** | `#screen-account` | G-01、G-02、G-03、J-02 | **本稿**（资料卡已有：[用户信息.html](../../用户信息.html)） |
| **系统管理** | `#screen-admin` | H-02 ~ H-07、J-02 | **本稿** |
| **状态页** | `#screen-status` | B-08、J-02、J-03 | **本稿** |

### 1.1 MVC 边界（仍不实现）

以下为 SPA/API 版专属，MVC 皮肤不实现，设计稿只在对应位置标注：

- C-12 表格/图表视图切换、B-10 手机深度适配（`@media` 基础兼容仍要做）。
- B-05 多标签本轮**纳入实现**：仅作用于 ACE 外壳的 iframe 标签，不引入 SPA 路由或页面状态保持。
- A-01 短信/邮箱验证码登录、A-05 MFA 登录、A-06 OAuth 回跳注册。
- F-03 SSE 实时流、F-04 移动端设备推送；MVC 由铃铛 60 秒轮询兜底。
- I-01 AI 助手本轮不纳入；E-03 独立 AI 诊断已废弃并禁止恢复，系统诊断由 AI 助手承接。

### 1.2 设计取舍（自主决策记录）

1. **顶栏保留 ACE 原生 `#438eb9`**，不改成白色。理由：外壳层属于 ACE 基因，`AceUiTests` 的静态色断言锁定该值；白化会破坏老用户认知，也会导致既有 E2E 失败。
2. **设置中心 Tab 顺序与命名对齐现有 `_Object_Nav.cshtml`**：基础设置、系统设置、星尘设置、数据中间件、魔方设置；列表型为邮件配置、短信配置、OAuth 配置、访问规则。没有另造"字典参数"Tab（字典参数仍走独立菜单 `/Admin/Parameter`）。
3. **状态页固定 5 张卡**，异常码分流（401/429）写在页尾说明，不额外增加第 6 张卡，避免冲淡"五态"。
4. **响应式用 `.narrow` 类模拟 992 断点**：设计稿顶部"390"宽度示意无需缩放浏览器即可看到手机布局；落地时改为 `@media (max-width: 992px)`，选择器一一对应。
5. **不引入 jQuery**：设计稿交互只用原生 JS；落地时页面已有 jQuery 3.6.0，可复用但不要新增依赖。
6. **多标签默认开启**：`CubeSetting.EnableTabs` 默认 `true`，关闭后完全回到单 iframe 行为；只改外壳，不改内容页。

---

## 2. 技术栈与现状

| 层 | 设计稿采用 | 运行时现状 | 说明 |
|----|-----------|-----------|------|
| CSS 框架 | Bootstrap 3.3.7（CDN） | `wwwroot/Content/bootstrap` 3.3.7 | 设计稿 CDN 仅用于双击预览 |
| 图标 | FontAwesome 4.7.0（CDN） | `wwwroot/Content/bootstrap/css/font-awesome.min.css` | 菜单图标由后端下发 `fa-*` 名 |
| 主题 | ACE 原生 + `ace-ui.css` 令牌 | `Content/ace/css/ace.min.css` + `Content/ace-ui.css` | 本稿所有色值取自 `--cube-*` 变量 |
| 脚本 | 原生 JS（无 jQuery） | jQuery 3.6.0 + `ace.js` + `Cube.js` | 落地时复用现有脚本，不新增依赖 |
| 图表 | ECharts 5.4.3（按需） | `Content/echarts/echarts.min.js` | 本稿 5 屏未使用图表 |
| 字体 | Microsoft YaHei / PingFang SC / Arial | 同左 | 正文 13px，表头 12.5px |

### 2.1 Bootstrap 3 已 EOL 的风险

Bootstrap 3.3.7 发布于 2016 年，3.x 最终版为 3.4.1（2019 年），官方已停止维护，当前主线是 Bootstrap 5。

| 风险 | 影响 | 控制措施 |
|------|------|----------|
| 不再有安全补丁 | 组件级 XSS/依赖漏洞只能自行修 | 不引入新的 BS3 插件；表单与富文本统一走服务端清理（J-04） |
| 依赖 jQuery | 额外体积、事件与异步风格落后 | 新交互用原生 JS；逐步替换非必要 jQuery 调用 |
| 缺少 CSS 变量与现代布局能力 | 换肤与响应式成本高 | 自建 `:root` 令牌（已在 `ace-ui.css` 落地） |
| 无障碍支持弱 | 弹层/下拉键盘与焦点管理不足 | 本稿补 `aria-*`、`focus-visible`、焦点顺序；落地时逐项核对 |
| 与现代组件视觉断层 | 新旧控件质感不一致 | 按《ACE-设计说明》§7 分层：外壳保持 ACE，内容层用中性令牌 |

> 结论：ACE 定位是"经典默认皮肤"，本轮只做壳层与内容层的精修，不做全面换代；需要现代化外观时切换到 BS5 皮肤（Tabler / AdminLTE 等），而不是突破 ACE 风格边界。

---

## 3. 设计令牌

设计稿 `:root` 中的短名与 `ace-ui.css` 的 `--cube-*` 变量一一对应；落地时直接复用变量，不新增硬编码色值。

| 设计稿令牌 | 取值 | 落地变量 | 用途 |
|-----------|------|----------|------|
| `--p` | `#2b7dbc` | `--cube-primary` | 主色：按钮、链接、选中态 |
| `--p-dark` | `#1f5f8e` | `--cube-primary-dark` | hover、按下、深色文字 |
| `--p-light` | `#e8f1f9` | `--cube-primary-light` | 选中底、浅色徽标底 |
| `--ace-navbar` | `#438eb9` | 建议新增 `--cube-ace-navbar` | ACE 顶栏蓝（E2E 锁定，不改） |
| `--ace-side` | `#f8f8f8` | 建议新增 `--cube-ace-side` | ACE 侧栏底色 |
| `--bg` | `#f0f2f5` | `--cube-bg` | 页面底色 |
| `--card` | `#fff` | `--cube-card` | 卡片、表格底色 |
| `--border` | `#e4e6e9` | `--cube-border` | 卡片/表格外框 |
| `--border-l` | `#eef1f4` | `--cube-border-light` | 卡片内分隔线 |
| `--text` | `#3a3f44` | `--cube-text` | 正文 |
| `--text-title` | `#262a2e` | `--cube-text-title` | 标题/强调 |
| `--text-muted` | `#8a9199` | `--cube-text-muted` | 次要说明、时间戳 |
| `--text-faint` | `#c3c9d1` | 建议新增 `--cube-text-faint` | 空值、占位、分隔符 |
| `--radius` | `6px` | `--cube-radius` | 控件圆角 |
| `--radius-lg` | `10px` | `--cube-radius-lg` | 卡片圆角（不超过 12px） |
| `--shadow` | `0 1px 3px rgba(0,0,0,.06), 0 1px 2px rgba(0,0,0,.04)` | `--cube-shadow` | 卡片阴影 |
| `--shadow-lg` | `0 6px 20px rgba(43,125,188,.10), 0 2px 6px rgba(0,0,0,.06)` | `--cube-shadow-lg` | 弹层阴影 |
| `--tbl-head` | `#f5f8fc` | 表头底色（既有值） | 表格表头 |
| `--tbl-line` | `#e5e9ee` | `--tbl-line`（标准档） | 表格行线 |
| `--tbl-hover` | `#f0f6fb` | `--tbl-hover`（标准档） | 行悬停 |
| `--tbl-stripe` | `#fafbfc` | `--tbl-stripe`（标准档） | 斑马纹 |
| `--nav-h` | `46px` | —（ACE 顶栏固定高度） | 顶栏高度 |
| `--side-w` | `210px` | —（`#sidebar` 宽度） | 侧栏展开 |
| `--side-w-min` | `46px` | —（sidebar-collapse） | 侧栏折叠 |

语义色沿用 ACE 原生值：成功 `#87b87f`、警告 `#ffb752`、危险 `#d9534f`、信息 `#6fb3e0`、紫 `#9583bf`；仅表达语义，不做装饰。表格三档分隔与行高密度见《[ACE-设计说明](../../ACE-设计说明.md)》§4。

---

## 4. 五屏说明

### 4.1 壳层与导航（`#screen-shell`）

**布局**：46px 深蓝顶栏（Logo/系统名、模块切换、菜单搜索、刷新、全屏、语言、主题、铃铛、租户、用户区）+ 210px 左侧多级菜单（折叠 46px）+ 面包屑 + 内容区。内容区用简版首页示意 KPI、快捷入口、最近动态与登录记录。

**交互**：

- 菜单一级展开/收起，二级缩进；当前项左侧 3px 主色指示条 + 浅蓝底。
- 侧栏底部"收起菜单"折叠为纯图标；≤992px 侧栏变抽屉，顶栏出现汉堡按钮，遮罩点击关闭。
- 菜单搜索（`Ctrl+K`）实时过滤，结果显示"名称 + 所在父级"，选中后切换 iframe 并展开父级菜单。
- 租户下拉仅 `CubeSetting.EnableTenant=true` 时渲染；用户下拉含个人中心、安全中心、我的消息、系统首页、退出登录。

**功能编号**：B-01（布局/折叠）、B-02（菜单权限/图标/高亮/面包屑）、B-03（用户区）、B-04（租户）、B-06（菜单搜索）、B-07（主题/语言）、B-09（响应式）、J-02（权限与反馈）。

### 4.2 通知（`#screen-notify`）

**布局**：左列 372px 铃铛下拉示意（未读数 + 最近 5 条 + 查看全部），右列消息中心（分类 Tabs + 筛选 + 批量操作 + 表格 + 分页），下方通栏通知偏好。

**交互**：

- 铃铛：未读数角标（>99 显示 99+），条目展开后停留 3 秒自动标记已读；已读只减计数，不立即移出列表。
- 消息中心：分类（全部/系统/业务/审批/安全/团队）、关键字、时间范围、读取状态筛选；标记已读、全部已读、处理、删除；删除需二次确认。
- 通知偏好：按类别配置站内信/邮件/短信；"安全告警"的站内信强制开启（`disabled`，附说明）。

**功能编号**：F-01（铃铛）、F-02（消息中心/偏好）、J-02（空/加载/错误）。**MVC 边界**：F-03 SSE、F-04 设备推送不实现，页脚注释明确写出。

### 4.3 个人中心与安全（`#screen-account`）

**布局**：左侧 300px 资料卡（头像、显示名、账号、角色、在线、登录次数、上次登录时间/IP、注册时间、快捷入口），右侧卡片栈：改密、邮箱与手机、第三方账号、MFA、危险区。

**交互**：

- 改密：当前密码/新密码/确认新密码，三段强度条 + 规则清单；保存后其它设备令牌失效。
- 邮箱/手机：掩码显示 + 更换/解绑；换绑需原、新联系方式双验证（验证码）。
- 第三方：微信已绑定（显示昵称与绑定时间）+ 解绑；其余平台"立即绑定"；解绑二次确认。
- MFA：按 `CubeSetting.EnableMfa` 显示；未开启时展示三步开通说明；关闭需再次输入动态码。
- 关闭账号：红色危险区，输入完整登录名后按钮才可用；30 天冷静期说明；另提供导出数据与撤销令牌。

**功能编号**：G-01（资料卡）、G-02（改密/绑定/第三方）、G-03（MFA/关闭账号）、J-02。

### 4.4 系统管理（`#screen-admin`）

五个区块纵向排列：

1. **角色权限树（H-02）**：左角色列表（管理员/财务专员/运维值班/只读审计/访客），右菜单树 × 6 个权限位；父子级联；底部保存条显示"已修改 3 项"。
2. **用户角色分配（H-03）**：用户搜索、主角色下拉、角色组多选、数据范围；附生效权限预览。
3. **设置中心（H-04）**：5 个单对象 + 4 个列表型 Tab，展示"系统设置"表单（站点名称、站点地址、备案号、版权、默认语言、开放注册/租户/文件管理开关）。
4. **文件管理（H-05）**：左侧目录树 + 右侧面包屑、工具栏、拖拽上传区、文件表格；删除进回收站。
5. **特殊页降级（H-07）**：接口型 Action / 无视图时展示说明页，给出请求路径、控制器、视图状态、返回内容与替代入口；不白屏、不 404。另列数据库、模型、值集、定时作业等系统页入口（H-06）。

**权限位**（与 `PermissionFlags` 一致）：

| 位 | 名称 | 说明 |
|----|------|------|
| `0x01` | 详情 Detail | 查看列表与详情 |
| `0x02` | 新增 Insert | 新建数据 |
| `0x04` | 修改 Update | 编辑数据 |
| `0x08` | 删除 Delete | 删除数据 |
| `0x10` | 审批 Approve | 审批类操作 |
| `0x20` | 导出 Export | 导出数据 |

**功能编号**：H-02、H-03、H-04、H-05、H-06、H-07、J-02。

### 4.5 状态页（`#screen-status`）

五张状态卡：403 无权限、404 未找到、500 服务异常、加载（spinner + 骨架）、空态（图标 + 文案 + 操作）。每张卡都提供明确出口（申请权限/返回工作台/重试/清空筛选），并展示请求编号或筛选条件。

**异常码分流**：401 → 登录页（带 returnUrl）；403/404/5xx → 本屏对应卡；429 → 顶部提示 + 倒计时禁用。页面不暴露堆栈与服务器路径。

**功能编号**：B-08、J-02、J-03。

### 4.6 多标签（B-05）

**布局**：内容区顶部 38px 标签栏，首页标签固定；标签横向滚动，右侧固定"刷新 / 关闭其他 / 关闭全部"。活动标签用主色下划线 + 深色文字，关闭按钮 hover 变红。

**交互**：

- 菜单点击先查 URL 是否已打开；已打开则切换并高亮左侧菜单，未打开则新增标签。
- 标签切换、iframe 加载完成都调用 `cubeLocateMenu`，保证左侧菜单与面包屑同步。
- 关闭当前标签后激活相邻标签；关闭其他/关闭全部保留首页标签。
- 标签只存 URL 与标题到 `sessionStorage`，刷新外壳后恢复；非激活标签懒加载，避免一次性创建全部 iframe。
- 最多 10 个标签；外部链接（`menu.NewWindow`）仍走浏览器新标签。
- `EnableTabs=false` 时不渲染标签栏，菜单点击恢复直接设置 iframe `src`。

**功能编号**：B-05、B-02（菜单高亮）、B-08（状态页在标签内正常显示）。

---

## 5. 落地映射

| 区块 | 设计稿内容 | 现有实现 | 状态 |
|------|-----------|----------|------|
| 壳层容器 | 顶栏 + 侧栏 + iframe 内容区 | `NewLife.CubeNC/Views/ACE/CubeIndex.cshtml` | 已有（iframe `name=main`） |
| 多标签 | 标签栏、关闭/刷新/会话恢复 | `Views/ACE/CubeIndex.cshtml` + `wwwroot/Content/js/cube-tabs.js` + `cube-tabs.css` + `CubeSetting.EnableTabs` | **本轮新增** |
| 顶栏 | Logo、菜单搜索、刷新/全屏/语言/主题、铃铛、租户、用户区 | `Views/ACE/_Navbar.cshtml` | 已有；全屏/主题按钮为设计新增，待补 |
| 左侧菜单 | 多级菜单、图标、高亮、折叠 | `Views/ACE/_Left.cshtml`、`_Left_Item.cshtml` | 已有（`#sidebar-collapse`） |
| 菜单搜索 | 搜索框 + 结果弹层 + 父级路径 | `Views/Shared/_MenuSearch.cshtml`、`wwwroot/Content/js/menu-search.js`、`menu-search.css` | 已有 |
| 面包屑 | 首页 / 一级 / 当前页 + 右侧说明 | `Views/ACE/_Layout_Nav.cshtml` | 已有 |
| 内容页布局 | 卡片、表格、分页、工具栏 | `Views/ACE/_Layout.cshtml`、`wwwroot/Content/ace-ui.css` | 已有（令牌与三档表格） |
| 铃铛 | 未读数、最近 5 条、全部已读 | `Views/Shared/_NotifyBell.cshtml`；`/Admin/NotificationRecord/NotifyCount`、`NotifyRecent`、`NotifyMarkRead`、`NotifyMarkAllRead` | 已有；面板按 #screen-notify 重做（级别圆点 + 分类标签 + 时间来源） |
| 消息中心 | 分类/状态/时间筛选、批量、分页 | `/Admin/NotificationRecord?channel=InApp` → `Areas/Admin/Views/NotificationRecord/Inbox.cshtml`；`NotificationRecordController` 的 `NotifyMarkReadBatch` / `NotifyHandleBatch` / `NotifyDeleteBatch` | 已有；分类 Tabs、批量处理已补齐 |
| 通知偏好 | 类别 × 渠道开关 | 无现成视图 | **待补**：按 ACE 目录结构新增 `Areas/Admin/Views/NotificationRecord/_Prefs.cshtml` 与对应控制器动作 |
| 资料卡 | 头像、角色、在线、登录统计 | `Areas/Admin/Views/User/Info.cshtml`、`Views/Shared/_User_AccountNav.cshtml` | 已有（见[用户信息.html](../../用户信息.html)）；个人中心已按本稿改为左侧资料卡 + 右侧卡片栈 |
| 修改密码 | 当前/新/确认 + 强度 | `Areas/Admin/Views/User/ChangePassword.cshtml`（移动端 `MChangePassword.cshtml`） | 已有；已补强度条、规则提示与显示/隐藏密码 |
| 邮箱/手机绑定 | 掩码、更换、验证码 | `User/Info` 表单 `Mail`/`Mobile` 字段；短信/邮件通道 `SmsConfig`/`MailConfig` | 部分已有；验证码换绑待补 |
| 第三方绑定 | 已绑定/未绑定、解绑 | `Areas/Admin/Views/User/Binds.cshtml`；`/Sso/Bind/{name}`、`/Sso/UnBind/{name}` | 已有；已改为绑定行卡片 |
| MFA 管理 | 状态、开通步骤、关闭 | `CubeSetting.EnableMfa` 已存在，无管理视图 | **待补**：新增 `Areas/Admin/Views/User/_Mfa.cshtml` 与 TOTP 管理动作（命名与 API 版 G-03 对齐） |
| 关闭账号/导出/令牌 | 二次确认、危险区 | `UserController.CloseAccount`、`ExportData`、`RevokeTokens` | 已有；注销已改为危险区 + 输入登录名二次确认 |
| 角色权限树 | 菜单树 × 6 权限位 | `Areas/Admin/Views/Role/SetPermission.cshtml`、`Role/_Form_Group.cshtml`、`RoleController.Valid`（`p{id}` / `pf{id}_{flag}`） | 已有；保存走 `POST /Admin/Role/Edit/{id}` |
| 用户角色分配 | 主角色 + 角色组 + 数据范围 | `Areas/Admin/Controllers/UserController.Edit`、`Areas/Admin/Models/UserModel.cs`（`RoleId`/`RoleIds`/`DepartmentId`） | 已有 |
| 设置中心 | 5 单对象 + 4 列表型 | `Common/ConfigController.cs`、`Areas/Admin/Views/Shared/_Object_Nav.cshtml`、`Views/Shared/ObjectForm.cshtml`；`/Admin/Core|Sys|Star|XCode|Cube`、`/Admin/MailConfig|SmsConfig|OAuthConfig|AccessRule` | 已有导航；聚合 Tabs 为设计建议，落地按独立路由 |
| 文件管理 | 树 + 列表 + 上传 | `Areas/Admin/Views/File/Index.cshtml`、`FileController`（`Index/Upload/Download/Delete/Compress/Decompress/Copy/Paste/Move`） | 已有；双卡片布局、目录搜索与折叠、拖拽上传、类型列均已对齐设计稿 |
| 特殊页降级 | 说明页 + 替代入口 | 无统一降级视图 | **待补**：视图查找失败时渲染 `Views/Shared/_NoView.cshtml`，禁止 404/白屏 |
| 状态页 | 403/404/500/加载/空态 | `Views/Shared/NoPermission.cshtml`、`Views/Shared/Error.cshtml`；加载/空态为通用列表状态 | 已有；加载/空态样式待统一 |
| E2E | 壳层色值、抽屉、表格 | `E2EMvcTest/Tests/AceUiTests.cs` | 已有基线，新增项需补用例 |

### 5.1 落地注意

1. **外壳层不改静态色**：`AceUiTests` 的 `TC-ACE-002/003` 锁定 `#438eb9` / `#f2f2f2` / `#f8f8f8`，改色会直接失败。
2. **表格样式复用三档配置**：消息中心、文件列表统一使用 `.table-data-list` + `TableStyle/TableDensity`，不要在页面内写行线色值。
3. **权限按钮显隐**：通知删除、角色保存、文件删除等按钮按 `PermissionFlags` 渲染，无权限不显示。
4. **通知中心不是新模块**：MVC 复用 `NotificationRecord` 通用列表，只在 `_NotifyBell.cshtml` 与列表筛选参数上扩展，不要新建重复实体。
5. **MFA 与偏好为"待补"**：实现前先登记《功能清单》待修复项，避免设计稿被误认为已实现。
6. **个人中心双栏布局**：资料/安全页使用 `Areas/Admin/Views/Shared/_User_AccountNav.cshtml` 提供左侧资料卡与快捷入口；用户管理下的列表/详情/编辑/审计页仍走 `_User_Nav.cshtml` 横向页签，两者不要混用。

---

## 6. 与已有专项稿的衔接

| 已有文档 | 覆盖内容 | 与本稿的关系 |
|----------|----------|--------------|
| [登录页-MVC版.html](../../登录页-MVC版.html) | A-01/A-02/A-08、品牌与错误提示 | 本稿不重复登录；壳层用户下拉的"退出登录"走 `/Admin/User/Logout`，最终回到该登录页 |
| [ACE-列表页.html](../../ACE-列表页.html) | C 列表、三档表格、分页、工具栏 | 消息中心、文件列表沿用同一表格/分页/工具栏令牌 |
| [ACE-表单页.html](../../ACE-表单页.html) | D 表单、两列栅格、聚焦态、按钮语义 | 改密、设置、绑定表单沿用两列栅格与聚焦光圈 |
| [工作台.html](../../工作台.html) | E 工作台 KPI/内容卡/快捷入口 | 壳层内容区只放简版首页，完整卡片仍以工作台稿为准 |
| [用户信息.html](../../用户信息.html) | G-01 资料卡与资料编辑 | 本稿资料卡与其视觉一致，补充安全相关卡片 |
| [ACE-设计说明.md](../../ACE-设计说明.md) | 表格三档、行高密度、§7 风格边界 | 本稿所有内容层组件遵循其令牌与边界；外壳层不做 reshape |
| [设计稿 README](../README.md) | 屏幕清单、通用要求、索引 | 本稿补的 5 屏对应 README §4 的 5 行 |

> 若设计稿与实现冲突，先改设计稿再改代码，避免规格漂移（README §6）。

---

## 7. 验收清单

### 7.1 设计稿自检（2026-12-04）

- [x] `<section class="screen">` 5 个，`id` 为 `screen-shell/notify/account/admin/status`，无重复 `id`
- [x] `.spec-bar` 5 个，含功能编号、标题、用途
- [x] 全文无英文占位词与待办标记；数据为真实中文业务数据
- [x] 头像全部为内联 SVG 首字母圆，无外链图片
- [x] 相对链接 5 个均指向存在的专项稿；页内 `#` 锚点全部有目标
- [x] JS：屏幕与 `location.hash` 双向同步；宽度 1440/2560/390 切换；`.narrow` 模拟 992 断点
- [x] 1440 与 390 视口无横向溢出（表格在容器内横滚）；控制台无报错（Chrome headless 抽检）

### 7.2 实现验收（落地时逐项勾选）

- [x] 壳层：顶栏元素齐全；菜单多级/高亮/折叠/抽屉；面包屑；租户切换；菜单搜索可用
- [x] 多标签：打开/切换/关闭/关闭其他/关闭全部/刷新/会话恢复/上限 10/懒加载；关闭配置后恢复单 iframe
- [x] 通知：铃铛未读/最近 5 条/查看全部；分类/关键字/时间/状态筛选；已读/全部已读/处理/删除；分页
- [x] 个人中心：资料字段正确；改密校验；第三方绑定/解绑；关闭账号二次确认（MFA 与验证码换绑见 §8，API 版专属）
- [x] 系统管理：6 个权限位与父子级联；角色保存；主角色 + 角色组；5+4 配置页路由；文件上传/下载/删除/压缩；目录树与拖拽上传
- [x] 状态页：403/404/429 正确渲染；空态不白屏；401 跳登录；加载态使用 spinner/骨架
- [x] 响应式：≤992 侧栏抽屉、单列、表格横滚、工具栏收敛；2K/4K 不畸形
- [x] MVC 边界：未新增 API 版专属能力；MFA/验证码登录/换绑均由 WebAPI + Vue 承载；B-05 仅做外壳多标签

---

## 8. 实现现状

| 项 | 实现位置 | 状态 |
|----|----------|------|
| 壳层与导航 | `Views/ACE/CubeIndex.cshtml`、`_Navbar.cshtml`、`_Left*.cshtml` | 已实现 |
| 多标签 B-05 | `cube-tabs.css/js` + `CubeSetting.EnableTabs` | 已实现 |
| 通知铃铛与消息中心 | `_NotifyBell.cshtml`、`NotificationRecord/Inbox.cshtml` | 已实现 |
| 文件管理目录树、搜索与拖拽上传 | `FileController.BuildTree`、`File/Index.cshtml` | 已实现：双卡片、目录搜索与窄屏折叠、拖拽上传、类型列与图标配色 |
| 权限树已修改计数 | `Role/SetPermission.cshtml` | 已实现 |
| 状态页 403/404/429 | `Views/Shared/Status.cshtml`、`UseStatusCodePagesWithReExecute` | 已实现 |
| 加载态与空态 | `ace-ui.css` 的 `.cube-spinner`/`.cube-skeleton`；`_List_Data.cshtml` 空态双按钮 | 已实现 |
| 设置中心页签 | `Areas/Admin/Views/Shared/_Object_Nav.cshtml` | 已实现：单行页签，列表型配置收进“更多设置”下拉 |
| 通知偏好 | WebAPI `/Notify/Preferences`、`/Notify/SavePreferences` + Vue `NotificationPage.vue` | API 版专属 |
| MFA 管理 | WebAPI `MfaController` + Vue `ProfileSecurity.vue` | API 版专属 |
| 邮箱/手机换绑 | WebAPI `/Auth/SendCode`(action=bind)、`/Auth/VerifyContact` + Vue `ProfileSecurity.vue` | API 版专属 |
| 暗色主题与主题切换、图表/表格视图切换 | — | 设计稿标注 SPA/API 专属 |
| 无视图降级页 H-07 | — | 不实现（MVC 已用状态页兜底） |

> MVC 定位为稳定期存量兼容与视觉维护，不新增业务功能；通知偏好、MFA、验证码换绑等新能力统一由 WebAPI + Vue 皮肤承载。

---

（完）
