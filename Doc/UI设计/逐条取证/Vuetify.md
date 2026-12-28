# Vuetify 皮肤 · 《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 仓库：C:\X\NewLife.Cube.Vuetify | 代码根：`NewLife.Cube.Vuetify/web/src`
> 判定口径：✅ = `web/src` 内真实实现且覆盖该条全部子能力；N/A = 清单 §5.5 明确不适用。
> 2026-12-28：E-03 独立 AI 诊断入口已废弃并移除（`diagnoseVisible`、`components/AiDiagnose.vue`、专用 SSE 与专用词条均已删除），禁止恢复；系统健康诊断统一由 AI 助手内的「系统诊断」快捷指令承接。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录能力开关/错误/限流/验证码/品牌语言 | ✅ | `views/login/index.vue`: `loginConfig`、`passwordEnabled`/`smsEnabled`/`mailEnabled`、`captcha`、`describeLoginError`（429/423） | 品牌取站点配置，语言切换可见 |
| A-02 | 注册页（用户名/手机/邮箱/OAuth，激活提示） | ✅ | `views/register/index.vue` + `utils/register.ts`: `validateRegister`、`sendCode`、`category`、`oauthToken`、激活提示 | 按 `register.enabled` 显示 |
| A-03 | 找回密码（渠道选择、两步重置） | ✅ | `views/login/forgot-password.vue` + `utils/forgot-password.ts`: `validateResetPassword`、`onSendCode`、`resetPassword` | 手机/邮箱渠道 |
| A-04 | 激活页（链接/验证码/重发） | ✅ | `views/activate/index.vue`: `activateByLink`、`activate`、`resend` | — |
| A-05 | MFA 二次验证 | ✅ | `views/login/index.vue`: `mfaVisible`、`submitMfa`、`cubeApi.user.mfaVerify` | 登录 code=-7 弹窗 |
| A-06 | OAuth 回跳注册/绑定 | ✅ | `views/register/index.vue`: `oauthToken`、`getOAuthPendingInfo`、`category='oauth'` | 回跳预填 |
| A-07 | SSO/OIDC/OAuth2 入口与绑定解绑 | ✅ | `views/login/index.vue`: `oauthLogin`→`/Sso/Login/{name}`、`ssoProvider`（OIDC/SSO 单入口）；`views/account/security.vue`: `/Sso/Bind`、`unbind` | — |
| A-08 | 退出登录（清状态回登录页） | ✅ | `layouts/default.vue`: `handleLogout`（`userStore.logout` + 清标签 + `/login`） | — |
| B-01 | 布局/多级菜单/侧栏折叠 | ✅ | `layouts/default.vue`: `v-navigation-drawer`（`:rail`/`:permanent`）、`MenuTree`、`toggleSidebar` | 左侧布局 + rail 折叠 |
| B-02 | 菜单权限过滤/visible/newWindow/图标/高亮/面包屑 | ✅ | `components/MenuTree.vue`、`utils/menu.ts`: `visibleMenus`/`findMenuChain`/`resolveMenuIcon`；`layouts/default.vue`: `breadcrumbs`/`activeMenuUrl` | 后端 MenuTree 已按权限下发 |
| B-03 | 用户信息区（头像/昵称/角色/工作台/个人/安全/退出） | ✅ | `layouts/default.vue`: 用户菜单（`roleText`、工作台/个人中心/安全中心/通知/退出） | 管理员另有系统管理分组 |
| B-04 | 租户切换器 | ✅ | `layouts/default.vue`: `tenantOptions`/`switchTenant`；`utils/tenant.ts` | 切换后刷新 |
| B-05 | 多标签（打开/关闭/其他/全部/刷新/恢复） | ✅ | `layouts/default.vue`: `createTab`/`openTab`/`closeTab`/`closeOtherTabs`/`closeAllTabs`、`TABS_KEY='cube.vuetify.tabs'` | 首页不可关，sessionStorage 恢复 |
| B-06 | 菜单搜索（名称/拼音/首字母，快捷入口） | ✅ | `layouts/default.vue`: `menuSearchVisible`/`searchResults`/`openFirstSearchResult`；`utils/menu.ts`: `searchMenus`（pinYin/initials）；`quickLinks` 过滤 `~` 根菜单 | Ctrl+K 打开 |
| B-07 | 主题/布局/语言切换与持久化 | ✅ | `stores/app.ts`: `setThemeMode`/`setCollapsed`（localStorage）；`utils/theme.ts`；`components/LanguageSwitch.vue` + `i18n/index.ts`: `setLocale`/`applyDocumentLocale` | 明/暗/跟随系统 |
| B-08 | 403/404/加载页（401 跳登录） | ✅ | `views/error/403.vue`、`404.vue`、`500.vue`；`router/index.ts`: `beforeEach`/`buildLoginLocation`；`DynamicPage`: `v-skeleton-loader` | 500 页补充服务异常 |
| B-09 | 响应式基础（2K/4K/平板/手机） | ✅ | `views/home/index.vue`/`DynamicPage`: `v-row`/`v-col` 断点；`styles/global.css`: `@media 1199.98/959.98`；`DynamicPage`: 树表/横滚；`.form-dialog` 1040→880→全屏 | 流体栅格按比例扩展 |
| B-10 | 手机深度适配（抽屉/触屏/折叠屏） | ✅ | `layouts/default.vue`: `isNarrow`/`temporary` 抽屉 + `mobileDrawer`；`styles/global.css`: `@media (pointer: coarse)` 44px 触控目标 | 折叠屏展开按断点切回常驻侧栏 |
| C-01 | 列表页框架（查询/工具栏/表格/分页/空加载错误/树表/只读） | ✅ | `views/dynamic/DynamicPage.vue`: `loadMeta`/`loadData`/`dataError`、`#no-data` + 刷新重试、`treeRows`、`isReadOnly` | 错误态与空态合一 |
| C-02 | 搜索区全控件 + 折叠 + 重置 | ✅ | `components/SearchBar.vue`: `isRangeField`/`rangeInputType`/`isMultiple`/地区与 LOV 复用 `FieldInput`；`utils/search.ts`；`handleReset` | 关键字/布尔/枚举/多选/日期/数值/地区/LOV |
| C-03 | 表格全 ItemType/超链接/虚拟列/彩色/行底色/列宽对齐横滚 | ✅ | `components/CellValue.ts`、`utils/renderers.ts`: `renderFieldCell`、`utils/format.ts`、`DynamicPage.cellRender`/`cellClass`/`rowProps`/`headers` | 列宽/对齐走共享 `resolveColumn*` |
| C-04 | 列设置（显隐/顺序/恢复/持久化/固定） | ✅ | `components/ColumnSetting.vue`、`utils/prefs.ts`: `loadColumnPrefs`/`saveColumnPrefs`/`applyColumnPrefs`、`DynamicPage.installColumnPrefs` | 固定操作列 |
| C-05 | 工具栏（添加/导入/导出/刷新/图表/高级/权限显隐） | ✅ | `DynamicPage`: `showAdd`/`showExport`/`showImport`/`state.canDevelop`、`customToolbar`、`toggleView` | 无权限不渲染 |
| C-06 | 导出 Excel/Csv/Json/Xml/Zip + 失败提示 | ✅ | `DynamicPage.handleExport`: `EXPORT_FORMATS`、`getExportUrl`、blob 下载；`downloadFailedRows` | 失败 message 提示 |
| C-07 | 导入自动识别 Excel/Csv/Json/Zip + 成败行 | ✅ | `DynamicPage.chooseImport`/`onImportFile`、`utils/importReport.ts`、`importResultVisible` + 失败行下载 | Zip 支持 |
| C-08 | 删除选中/删除全部（按查询条件） | ✅ | `DynamicPage.handleBatchDelete`/`doBatchDelete`、`canDeleteAll`（`currentQuery` 非空）、`deleteAllVisible`/`doDeleteAll` | 无条件禁用 |
| C-09 | 清空表/备份/备份导出/恢复（开发模式） | ✅ | `DynamicPage.handleDevelop`（`Backup\|BackupAndExport\|Restore\|Clear`）+ `state.canDevelop` + `askConfirm` 二次确认 | — |
| C-10 | 操作列/批量条/批量启停/自定义批量/双击编辑 | ✅ | `DynamicPage` `#item.actions`、`onRowDblclick`、`batchToolbar`、`batchSetEnable` | 查看/编辑二选一、删除/恢复 |
| C-11 | 统计行（同列格式/数值对齐/总计） | ✅ | `DynamicPage` `#bottom` + `statValue`/`isNumericField`/`displayFields` | 首列“合计” |
| C-12 | 图表 ECharts 切换/resize/释放 | ✅ | `DynamicPage.viewMode`/`toggleView`/`loadChartData`/`setChartRef`/`onChartResize`；`shouldDisposeCharts` | 空图表空态 |
| C-13 | 自定义 toolbar/字段渲染器/preset/M3 页面 | ✅ | `utils/renderers.ts`: `registerFieldRenderer`/`registerPageRenderer`/`getPageRenderer`；`DynamicPage.pageRenderer`/`runToolbarItem`；`PageLogic` preset | 字段 `view` 命中渲染器 |
| D-01 | 表单/详情框架（字段集/分组/栅格/只读/单对象分流） | ✅ | `DynamicPage`: `formFields`/`formGroups`、`.form-dialog` 三档宽度、`detailVisible`/`detailFields`、`configMode` | 分组 + sticky 底栏 |
| D-02 | 基础控件（文本/大文本/布尔/数字/日期/下拉/多选/密码） | ✅ | `components/FieldInput.vue`: `wt==='switch'`/`number`/`datetime\|date\|time`/`isSelect`(multi)/`password`/`isTextarea` | — |
| D-03 | 完整 ItemType（LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map） | ✅ | `FieldInput.vue`: `area`/`timeSpan`/`isSelect`(LOV)/`markdown\|html`/`json`/`color`/`icon`/`image\|file`；`utils/lov.ts` | 大文本全宽 |
| D-04 | 必填/fieldErrors/只读/说明/保存反馈/未保存确认 | ✅ | `DynamicPage.submitForm`（`validateFields`/`ApiError.fieldErrors`）、`formErrors`、`requestCloseForm`/`discardAndClose`、`fieldHint` | 脏检查弹窗 |
| D-05 | 附件上传/预览/下载/回填 | ✅ | `FieldInput` `image\|file` + `utils/upload.ts`: `detectPlatform`/限制；`DynamicPage` 详情文件/图片链接 | — |
| D-06 | 单对象配置页（读取/编辑/保存/设置中心） | ✅ | `DynamicPage.configMode`/`loadConfigData`/`saveConfig` + `components/ConfigNav.vue`；`views/admin/settings.vue`（5 单对象 + 4 列表） | 设置中心复用 |
| E-01 | 工作台渲染（KPI/卡片/监控/快捷/个人/系统） | ✅ | `views/home/index.vue`: `createWorkbenchLoader`/`buildWorkbenchView`/`appendMonitorPoint`、KPI/监控/快捷入口/个人卡片 | — |
| E-02 | 卡片布局（拖动/隐藏/恢复/保存/重置） | ✅ | `views/home/index.vue`: `createWidgetLayoutLoader`/`mergeWidgetsWithLayout`/`moveWidget`、`onDragStart`/`onDropOn`、`hiddenWidgets`、`saveLayoutChanges`/`resetLayoutChanges` | — |
| E-03 | AI 诊断入口（管理员 SSE 报告） | 🚫 已废弃（已移除，禁止恢复） | 原 `views/home/index.vue` 的 `diagnoseVisible`、`components/AiDiagnose.vue` 与 `/Admin/Index/AiDiagnose` SSE 已删除；`components/AiAssistant.vue` 保留「系统诊断」快捷指令，经 `/Ai/AiChat` 承接 | 独立入口禁止恢复；单测 `page-purpose` 防回归 |
| F-01 | 铃铛（未读数/最近消息/查看全部） | ✅ | `components/NotifyBell.vue` + `api/notify.ts`: `count`/`recent`、已读/全部已读 | — |
| F-02 | 消息中心（分类/已读/时间/关键字/偏好） | ✅ | `views/notify/index.vue`: 分类/已读/时间/关键字筛选、`markRead`/`markAllRead`/`remove`/`handle`、`preferences` | 三栏布局 |
| F-03 | SSE 实时流 + 断线重连 + 轮询兜底 | ✅ | `utils/notifyStream.ts`（`createNotifyStream`/重连/轮询）、`api/notify.ts`: `streamTicket` | 令牌不进 URL |
| F-04 | 移动端推送设备注册/注销 | ✅ | `views/notify/index.vue`: `registerDevice`/`unregisterDevice`；`api/notify.ts`: `registerDevice`/`unregisterDevice` | 显示设备状态 |
| G-01 | 个人中心（头像/显示名/角色/在线/登录次数/上次登录/IP/注册时间） | ✅ | `views/account/profile.vue`: `info?.logins`/`lastLogin`/`lastLoginIP`/`registerTime`、头像上传、`updateProfile` | — |
| G-02 | 改密/绑定换绑邮箱手机/第三方绑定解绑 | ✅ | `views/account/security.vue`: `changePassword`/`verifyContact`/`sendCode`/`binds`/`unbind`/`/Sso/Bind` | — |
| G-03 | MFA 管理（开关/状态）+ 关闭账号 | ✅ | `views/account/security.vue`: `mfaStatus`/`mfaSetup`/`mfaActivate`/`mfaDisable`/`closeAccount` | 按 mfaAvailable 显示 |
| H-01 | 通用实体页（列表/表单/树表/只读按 meta） | ✅ | `views/dynamic/DynamicPage.vue`；`:type+` 路由；`treeRows`/`isReadOnly` | — |
| H-02 | 角色权限树（菜单树 + 权限位 + 保存） | ✅ | `views/admin/role-permission.vue` + `components/PermissionTree.vue`；`/Admin/Role/PermissionTree`/`SavePermission` | — |
| H-03 | 用户角色分配（主角色 + 角色组） | ✅ | `views/admin/user-roles.vue`: `roleId`/`roleIds` + PUT `/api/Admin/User` | — |
| H-04 | 设置中心（5 单对象 + 4 列表） | ✅ | `views/admin/settings.vue`: `singleConfigs`(5)/`listConfigs`(4) | — |
| H-05 | 文件管理（浏览/上传/下载/压缩/解压/复制/移动/删除） | ✅ | `views/admin/files.vue`: `/Admin/File*`；`router/index.ts`: `Admin/File` → `/admin/files` | 本次修复：菜单路径映射 |
| H-06 | 数据库/模型/值集/作业/部件/通知发送 | ✅ | `views/admin/database.vue`、`lov.vue`、`widgets.vue`、`notify-send.vue`；model/jobs 复用 `DynamicPage`；`router/index.ts` 映射 `/Cube/Widget`、`/Admin/NotificationSend` | 本次修复：两条菜单路径映射 |
| H-07 | 特殊页降级（无 meta 不白屏/404） | ✅ | `DynamicPage` `metaError` + `v-empty-state`；`views/admin/special.vue` 工具清单 | — |
| I-01 | AI 助手（开关/SSE/上下文/表单桥/Markdown/Mermaid） | ✅ | `components/AiAssistant.vue`（`enabled`、`/Ai/AiChat`、`/Ai/OperationResult`）、`utils/aiContext.ts`/`aiFormBridge.ts`/`aiMarkdown.ts`/`mermaidRenderer.ts` | — |
| J-01 | 全页面多语言 + 后端下发 + RTL | ✅ | `i18n/index.ts`（11 语选项、`setLocale`/`applyDocumentLocale`）、`views/login/index.vue` 品牌文案已入词表、`plugins/vuetify.ts` `createVuetifyAdapter` + `App.vue` `useLocale().current` 同步组件库语言 | 本次修复：Vuetify 内置文案随语言切换；`App.vue :rtl` |
| J-02 | 加载/空/错误/重试/反馈/危险确认/权限显隐 | ✅ | `DynamicPage` `v-skeleton-loader`/`#no-data` + 刷新重试/`askConfirm`/`showAdd...`；`components/AppToast.vue`；`utils/permission.ts` | — |
| J-03 | 401/403/429 + 令牌只走 Authorization + SSE ticket | ✅ | `utils/errors.ts`: `describeError`/`isRateLimited`（Retry-After）；`api/index.ts`: `Authorization`；`api/notify.ts`: `streamTicket` | 401 共享层跳登录 |
| J-04 | XSS 清理 + 上传类型/大小限制提示 | ✅ | `utils/sanitize.ts`、`utils/markdown.ts`、`utils/mermaidRenderer.ts`、`utils/upload.ts`: `validateUpload`/`DEFAULT_MAX_MB`/`FILE_ACCEPT` | 上传前按类型/大小拦截 |
| J-05 | 设计稿与主题 token 体系 | ✅ | `theme/tokens.ts`: `LIGHT`/`DARK`/`toVuetifyColors`；`plugins/vuetify.ts`: `cubeLight`/`cubeDark`；`styles/global.css` 引用 `--cube-*` 令牌 | 组件颜色来自令牌，不硬编码 |
