# NaiveUI 皮肤 · 《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 仓库：C:\X\NewLife.Cube.NaiveUI | 代码根：`NewLife.Cube.NaiveUI/web/src`
> 判定口径：✅ = `web/src` 内真实实现且覆盖该条全部子能力；N/A = 清单 §5.5 明确不适用。
>
> 2026-12-28：E-03 独立 AI 诊断入口已废弃并移除（`canDiagnose`、`openDiagnose`、诊断弹窗、`/api/Admin/Index/AiDiagnose` 专用 SSE 与专用词条均已删除），禁止恢复；系统健康诊断统一由 AI 助手内的「系统诊断」快捷指令承接。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录能力开关/错误/限流/验证码/品牌语言 | ✅ | `views/login/index.vue`: `loginConfig`、`passwordEnabled`、`smsEnabled`、`mailEnabled`、`showCaptcha`/`loadCaptcha`、`describeLoginError`（429/423） | 品牌取 `siteConfig.logo/name`，语言切换在登录页可用 |
| A-02 | 注册页（用户名/手机/邮箱/OAuth，激活提示） | ✅ | `views/login/register.vue`: `activeTab`、`sendCode`、`category`、`oauthMode`、`pendingMessage`/`successActivate` | 按 `register.enabled` 显示入口 |
| A-03 | 找回密码（渠道选择、两步重置） | ✅ | `views/login/forgot-password.vue`: `step`、`onSendCode`、`cubeApi.user.resetPassword` | 按账号格式切短信/邮件 |
| A-04 | 激活页（链接/验证码/重发） | ✅ | `views/activate/index.vue`: `activateByLink`、`activate`、`resend`、`sendActivateCode` | 支持 `token+account` 链接激活 |
| A-05 | MFA 二次验证 | ✅ | `views/login/index.vue`: `mfaVisible`、`mfaToken`、`submitMfa`、`cubeApi.user.mfaVerify`（code=-7） | 登录返回 mfaToken 后弹窗 |
| A-06 | OAuth 回跳注册/绑定 | ✅ | `views/login/register.vue`: `oauthMode`、`form.oauthToken`、`getOAuthPendingInfo`、`category='oauth'` | 预填第三方信息 |
| A-07 | SSO/OIDC/OAuth2 入口与绑定解绑 | ✅ | `views/login/index.vue`: `oauthLogin`→`/Sso/Login/{name}`；`views/account/security.vue`: `binds`/`unbind`、`/Sso/Bind` | 未绑定回跳 `/login?ssoPending=1` |
| A-08 | 退出登录（清状态回登录页） | ✅ | `layouts/default.vue`: `handleLogout`（`userStore.logout()` + `notifyStore.reset()` + 清 `cube.naive.tabs` + `/login`） | — |
| B-01 | 布局/多级菜单/侧栏折叠 | ✅ | `layouts/default.vue`: `n-layout-sider`（`collapse-mode="width"`）、`isTop` 顶栏、`n-menu :options`、`appStore.toggleCollapsed` | 左右 + 上下两种布局 |
| B-02 | 菜单权限过滤/visible/newWindow/图标/高亮/面包屑 | ✅ | `utils/menu.ts`: `filterMenus`、`findMenuChain`、`findMenuByPath`、`isMenuVisible`；`layouts/default.vue`: `toMenuOptions`、`selectedKey`、`breadcrumb`；`utils/icons.ts`: `resolveMenuIcon` | 权限由后端 MenuTree 过滤，前端再滤 `visible` |
| B-03 | 用户信息区（头像/昵称/角色/工作台/个人/安全/退出） | ✅ | `layouts/default.vue`: `userMenuOptions`、`onUserMenuSelect`、`roleName`、`userStore.avatar` | 另含在线状态与通知入口 |
| B-04 | 租户切换器 | ✅ | `layouts/default.vue`: `tenantOptions`、`tenantMenuOptions`、`onTenantSelect`；`utils/tenant.ts`: `saveTenant` | 切换后刷新页面 |
| B-05 | 多标签（打开/关闭/其他/全部/刷新/恢复） | ✅ | `layouts/default.vue`: `createTab`/`openTab`/`closeTab`/`closeOtherTabs`/`closeAllTabs`、`TABS_KEY='cube.naive.tabs'`、`ensureHomeTab` | 首页不可关，sessionStorage 恢复 |
| B-06 | 菜单搜索（名称/拼音/首字母，快捷入口） | ✅ | `utils/menu.ts`: `menuSearchText`（name/displayName/pinYin/initials）、`filterMenus` 保留祖先、`isQuickEntry` 滤 `~`；`layouts/default.vue`: Ctrl+K `onGlobalKeydown` | 搜索命中自动展开分组 |
| B-07 | 主题/布局/语言切换与持久化 | ✅ | `stores/app.ts`: `setThemeMode`/`setLayoutMode`；`utils/theme.ts`/`utils/layout.ts` 持久化；`components/AppSettings.vue`；`components/LanguageSwitch.vue` + `utils/language.ts` | 语言同步 `html lang/dir` 与 Accept-Language |
| B-08 | 403/404/加载页（401 跳登录） | ✅ | `views/error/403.vue`、`views/error/404.vue`；`router/index.ts`: `beforeEach` + `buildLoginLocation`；`components/ApiErrorListener.vue` | 403/429/5xx 统一提示 |
| B-09 | 响应式基础（2K/4K/平板/手机） | ✅ | `views/home/index.vue`/`DynamicPage`/`admin/Settings.vue`: `n-grid responsive="screen"`；`styles/index.css`: `@media max-width 1199/959/767`；`DynamicPage`: `tableScrollX`/`:scroll-x`；`.form-grid` 3→2→1 列 | 大屏按流体栅格等比扩展，表格横向滚动 |
| B-10 | 手机深度适配（抽屉/触屏/折叠屏） | ✅ | `layouts/default.vue`: `isNarrow`（`shouldAutoCollapseSidebar`）、`n-drawer` + `mobileMenu`；`styles/index.css`: `@media (pointer: coarse)`；`SearchBar`/`LanguageSwitch` 767 断点 | 折叠屏展开按平板断点自动收起 |
| C-01 | 列表页框架（查询/工具栏/表格/分页/空加载错误/树表/只读） | ✅ | `views/dynamic/DynamicPage.vue`: `loadMeta`/`loadData`/`dataError`、`#empty` 空态、`refresh` 重试、`treeField`/`buildTreeRows`、`isReadOnly`/`showAdd` | 本次修复：空态与错误重试 |
| C-02 | 搜索区全控件 + 折叠 + 重置 | ✅ | `components/SearchBar.vue`、`SearchControl.vue`、`RangeControl.vue`、`LovSelect.vue`；`utils/search.ts`: `searchControlOf`；`DynamicPage.handleReset` | 布尔/枚举/多选/dataSource/LOV/地区/日期与数值区间 |
| C-03 | 表格全 ItemType/超链接/虚拟列/彩色/行底色/列宽对齐横滚 | ✅ | `DynamicPage.cellRender`、`utils/format.ts`: `formatFieldValue`、`resolveFieldLink`；`utils/renderers.ts`: `resolveCellRenderer`；`utils/rowStyle.ts`: `resolveCellClass`、`resolveRowClass`；`resolveColumnWidth/Align` | 固定操作列 + 横向滚动 |
| C-04 | 列设置（显隐/顺序/恢复/持久化/固定） | ✅ | `components/ColumnSetting.vue`；`utils/prefs.ts`: `loadColumnPrefs`、`saveColumnPrefs`、`applyColumnPrefs`；`DynamicPage.installColumnPrefs`/`loadServerColumnPrefs` | 本地 + 服务端偏好 |
| C-05 | 工具栏（添加/导入/导出/刷新/图表/高级/权限显隐） | ✅ | `DynamicPage`: `showAdd`、`showDelete`、`showExport`、`showImport`、`state.canDevelop`、`customToolbar`、`toggleView` | 无权限按钮不渲染 |
| C-06 | 导出 Excel/Csv/Json/Xml/Zip + 失败提示 | ✅ | `DynamicPage.handleExport`: `EXPORT_FORMATS`、`cubeApi.page.getExportUrl`、`responseType='blob'`、`EXPORT_EXT` | 文件名按实体名 + 日期 |
| C-07 | 导入自动识别 Excel/Csv/Json/Zip + 成败行 | ✅ | `DynamicPage.chooseImport`/`onImportFile`（accept `.xlsx,.xls,.csv,.json,.zip`）、`ImportResultDialog`、`utils/importReport.ts` | Zip 由后端解析，E2E 覆盖五格式 |
| C-08 | 删除选中/删除全部（按查询条件） | ✅ | `DynamicPage.handleBatchDelete`（`logic.deleteSelect`）、`openDeleteAll`/`confirmDeleteAll`（`hasActiveSearch`、`summarizeSearch`、`logic.deleteAll`） | 无条件时禁用并提示；输入确认词 |
| C-09 | 清空表/备份/备份导出/恢复（开发模式） | ✅ | `DynamicPage.developOptions`/`handleDevelop`（`/Develop?act=Backup\|BackupAndExport\|Restore\|Clear`）+ `state.canDevelop` 显隐 + `dialog.warning` | 生产由后端拒绝 |
| C-10 | 操作列/批量条/批量启停/自定义批量/双击编辑 | ✅ | `DynamicPage.renderActions`、`rowProps.onDblclick`、`batchToolbar`（`include: keys`）、`batchSetEnable` | 查看/编辑二选一，删除/恢复齐全 |
| C-11 | 统计行（同列格式/数值对齐/总计） | ✅ | `DynamicPage.summaryRow`/`statValue` + `n-data-table :summary` + `formatFieldValue` | 首列显示“总计” |
| C-12 | 图表 ECharts 切换/resize/释放 | ✅ | `DynamicPage.viewMode`/`toggleView`/`loadChartData`/`setChartRef`/`onChartResize`；`shouldDisposeCharts` 释放 | 空图表显示空态 |
| C-13 | 自定义 toolbar/字段渲染器/preset/M3 页面 | ✅ | `utils/renderers.ts`: `registerCellRenderer`、`registerToolbarRenderer`、`registerPageRenderer`；`DynamicPage.pageRenderer`/`runToolbarItem`；`PageLogic` preset | 本次修复：补 M3 整页渲染器 |
| D-01 | 表单/详情框架（字段集/分组/栅格/只读/单对象分流） | ✅ | `DynamicPage`: `formFields`/`groups`/`formGroups`、`.form-grid` 3/2/1 列、`detailVisible`/`detailFields`、`configMode` | 表单弹窗 1040px + sticky 底栏 |
| D-02 | 基础控件（文本/大文本/布尔/数字/日期/下拉/多选/密码） | ✅ | `components/FieldInput.vue`: text/textarea/switch/number/date/datetime/time/select(multiple)/password | 统一走共享 `resolveWidget` |
| D-03 | 完整 ItemType（LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map） | ✅ | `FieldInput.vue`: `area`/`timeSpan`/`LovSelect`/`RichTextField`/`JsonField`/`color`/`IconSelect`/`UploadField`/`link`；`isWideField` 全宽 | Map 字段走 `mapInput` |
| D-04 | 必填/fieldErrors/只读/说明/保存反馈/未保存确认 | ✅ | `DynamicPage.submitForm`（`validateFields`/`formatFieldErrors`/`ApiError.fieldErrors`）、`requestCloseForm`、`onBeforeRouteLeave`、`onBeforeUnload` | 保存成功/失败均有 message |
| D-05 | 附件上传/预览/下载/回填 | ✅ | `components/UploadField.vue`: `maxSizeMb`/`sizeExceeded`/`accept`；`DynamicPage` 详情文件链接、`cubeApi.page.uploadFile` | 图片显示缩略图 |
| D-06 | 单对象配置页（读取/编辑/保存/设置中心） | ✅ | `DynamicPage.configMode`/`loadConfigData`/`saveConfig`（PUT `typePath`）+ `components/ConfigPanel.vue`；`views/admin/Settings.vue`（5 单对象 + 4 列表） | 无编辑权限显示只读提示 |
| E-01 | 工作台渲染（KPI/卡片/监控/快捷/个人/系统） | ✅ | `views/home/index.vue`: `createWorkbenchLoader`、`buildWorkbenchView`、`appendMonitorPoint`、`kpis`/`monitorPoints`/`quickLinks`/`profile` | 不设独立 AI 诊断入口（E-03 已废弃并移除，禁止恢复） |
| E-02 | 卡片布局（拖动/隐藏/恢复/保存/重置） | ✅ | `views/home/index.vue`: `createWidgetLayoutLoader`、`mergeWidgetsWithLayout`、`moveWidget`、`onDragStart`/`onDropOn`、`hideWidget`/`restoreWidget`、`saveLayoutChanges`/`resetLayoutChanges` | 编辑态显隐卡片 |
| E-03 | AI 诊断入口（已废弃，禁止恢复） | 🚫 已废弃（已移除，禁止恢复） | 原 `views/home/index.vue` 的 `canDiagnose`、`openDiagnose`、诊断弹窗与 `/api/Admin/Index/AiDiagnose` SSE 已删除；`components/AiAssistant.vue` 保留「系统诊断」快捷指令，经 `/Ai/AiChat` 承接 | 独立入口禁止恢复；单测 `sys-info` 防回归 |
| F-01 | 铃铛（未读数/最近消息/查看全部） | ✅ | `components/NotificationBell.vue`: `notifyStore.unread`/`recent`、`markAll`/`markRead`、查看全部 | SSE 状态标识 |
| F-02 | 消息中心（分类/已读/时间/关键字/偏好） | ✅ | `views/notify/index.vue`: 分类/已读/时间/关键字筛选、`markRead`/`markAllRead`/`remove`/`handle`、`preferences`/`savePreferences` | 三栏为主，窄屏降级 |
| F-03 | SSE 实时流 + 断线重连 + 轮询兜底 | ✅ | `stores/notify.ts`: `createNotifyStream`、`reconnect`、`fetchCount`/`fetchRecent`；`utils/notify.ts`: `streamTicket`、`parseCountEvent` | 一次性 ticket，令牌不进 URL |
| F-04 | 移动端推送设备注册/注销 | ✅ | `views/notify/index.vue`: `registerDevice`/`unregisterDevice` → `/Notify/RegisterDevice`、`/Notify/UnregisterDevice` | 显示设备列表 |
| G-01 | 个人中心（头像/显示名/角色/在线/登录次数/上次登录/IP/注册时间） | ✅ | `views/account/profile.vue`: `info.logins`、`lastLogin`、`lastLoginIP`、`registerTime`、`updateProfile` | 头像上传 |
| G-02 | 改密/绑定换绑邮箱手机/第三方绑定解绑 | ✅ | `views/account/security.vue`: `changePassword`、`verifyContact`、`sendCode`、`binds`/`unbind`、`/Sso/Bind` | 验证码倒计时 |
| G-03 | MFA 管理（开关/状态）+ 关闭账号 | ✅ | `views/account/security.vue`: `mfaStatus`、`startMfaSetup`、`activateMfa`、`disableMfa`、`closeAccount` | 按 `security.mfaAvailable` 显示 |
| H-01 | 通用实体页（列表/表单/树表/只读按 meta） | ✅ | `views/dynamic/DynamicPage.vue` 全 `/meta` 渲染；`detectTreeField`/`buildTreeRows`；`isReadOnly` | 路由 `:type+` 覆盖所有实体 |
| H-02 | 角色权限树（菜单树 + 权限位 + 保存） | ✅ | `views/admin/RolePermission.vue`: `/Admin/Role/PermissionTree`、`/Admin/Role/SavePermission`、`PermRow`/`toggle` | 角色切换加载树 |
| H-03 | 用户角色分配（主角色 + 角色组） | ✅ | `views/admin/UserRole.vue`: `roleId`/`roleIds`、`saveRoles`（PUT `/api/Admin/User`） | 支持跳转权限树 |
| H-04 | 设置中心（5 单对象 + 4 列表） | ✅ | `views/admin/Settings.vue`: `singleConfigs`、`listConfigs`、`ConfigPanel` | — |
| H-05 | 文件管理（浏览/上传/下载/压缩/解压/复制/移动/删除） | ✅ | `views/admin/FileManager.vue`: `/Admin/File*` 系列接口；`router/index.ts`: `Admin/File` → `/admin/files` | 本次修复：菜单路径映射 |
| H-06 | 数据库/模型/值集/作业/部件/通知发送 | ✅ | `views/admin/DbPage.vue`、`LovPage.vue`、`WidgetsPage.vue`、`NotifySendPage.vue`；model/jobs 复用 `DynamicPage`；`router/index.ts` 映射 `/Cube/Widget`、`/Admin/NotificationSend` | 本次修复：两条菜单路径映射 |
| H-07 | 特殊页降级（无 meta 不白屏/404） | ✅ | `DynamicPage.metaError` 降级卡片 + `views/admin/SpecialPage.vue` 专用页清单；E2E `/Demo/Unsupported` | 有返回/复制地址/回首页 |
| I-01 | AI 助手（开关/SSE/上下文/表单桥/Markdown/Mermaid） | ✅ | `components/AiAssistant.vue`: `enabled`、`/Ai/AiChat`、`/Ai/OperationResult`；`utils/aiContext.ts`、`aiFormBridge.ts`、`aiMarkdown.ts`、`mermaidRenderer.ts` | 按 `Site.features.ai.enabled` 显示；系统诊断由对话内「系统诊断」快捷指令承接 |
| J-01 | 全页面多语言 + 后端下发 + RTL | ✅ | `utils/i18n.ts`（zh-CN/zh-TW/en-US/ar-SA，en-US 回退）、`utils/language.ts`: `applyDocumentLanguage`/`languageHeaders`、`api/index.ts` 附加 Accept-Language；`App.vue`: `NConfigProvider :locale/:date-locale` | 菜单/字段/枚举随请求语言由后端下发 |
| J-02 | 加载/空/错误/重试/反馈/危险确认/权限显隐 | ✅ | `DynamicPage`: `n-spin`/`loading`、`#empty`、`dataError` + 重试、`message`/`dialog.warning`、`showAdd/...`；`utils/auth` `hasPermissionAction` | 本次修复：空态与重试入口 |
| J-03 | 401/403/429 + 令牌只走 Authorization + SSE ticket | ✅ | `components/ApiErrorListener.vue`（403/429/5xx）；`api/index.ts`: `headers.Authorization`；`utils/notify.ts`: `POST /Notify/StreamTicket` + `EventSource` 仅 ticket | 401 由共享请求层跳登录 |
| J-04 | XSS 清理 + 上传类型/大小限制提示 | ✅ | `utils/sanitize.ts`: `sanitizeHtml`（标签/属性/协议白名单）、`utils/markdown.ts`、`utils/mermaidRenderer.ts`: `sanitizeMermaidCode`；`UploadField`: `maxSizeMb`/`sizeExceeded` | — |
| J-05 | 设计稿与主题 token 体系 | ✅ | `styles/index.css`: `:root` 品牌/字号/间距/圆角令牌；`App.vue`: `themeOverrides`（主色/圆角/控件高/侧栏） | 令牌与《NaiveUI-设计说明》§3 对齐 |
