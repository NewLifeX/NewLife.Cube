# ArcoVue 皮肤 · 《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 仓库：C:\X\NewLife.Cube.ArcoVue | 代码根：`NewLife.Cube.ArcoVue/web/src`
> 判定口径：✅ = `web/src` 内真实实现且覆盖该条全部子能力；N/A = 清单 §5.5 明确不适用。
> 2026-12-28 复核：E-03 独立 AI 诊断入口已废弃并移除，禁止恢复；系统健康诊断统一由 AI 助手「系统诊断」快捷指令承接（I-01）。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录能力开关/错误/限流/验证码/品牌语言 | ✅ | `views/login/index.vue`: `loginConfig`、`passwordEnabled`/`smsEnabled`/`mailEnabled`、`getCaptcha`、429/423 分支 | 品牌取站点配置 |
| A-02 | 注册页（用户名/手机/邮箱/OAuth，激活提示） | ✅ | `views/login/register.vue`: `activeTab`、`sendCode`、`category`、激活提示 | 按 `register.enabled` 显示 |
| A-03 | 找回密码（渠道选择、两步重置） | ✅ | `views/login/forgot-password.vue`: `step`、`onSendCode`、`resetPassword` | 手机/邮箱渠道 |
| A-04 | 激活页（链接/验证码/重发） | ✅ | `views/activate/index.vue`: `activateByLink`/`activate`/`resend` | — |
| A-05 | MFA 二次验证 | ✅ | `views/login/index.vue`: `mfaToken`/`mfaVerify`、`mfa_required` 解析 | 登录后弹窗 |
| A-06 | OAuth 回跳注册/绑定 | ✅ | `views/login/register.vue`: `oauthToken`/`getOAuthPendingInfo`/`category='oauth'` | — |
| A-07 | SSO/OIDC/OAuth2 入口与绑定解绑 | ✅ | `views/login/index.vue`: `oauthLogin`→`/Sso/Login/{name}`；`views/account/security.vue`: `/Sso/Bind`、`unbind` | — |
| A-08 | 退出登录（清状态回登录页） | ✅ | `layouts/default.vue`: `handleLogout`（`userStore.logout` + 清标签 + `/login`） | — |
| B-01 | 布局/多级菜单/侧栏折叠 | ✅ | `layouts/default.vue`: `showSider`、`appStore.layoutMode`（side/top/mix）、`a-layout-sider collapsible`、`MenuTree` | 三种布局 |
| B-02 | 菜单权限过滤/visible/newWindow/图标/高亮/面包屑 | ✅ | `utils/menu.ts`: `filterVisibleMenus`/`filterMenus`/`normalizeMenuUrl`；`components/MenuTree.vue`、`utils/icons.ts`: `resolveMenuIcon`；`layouts/default.vue`: `breadcrumb` | 后端已按权限下发 |
| B-03 | 用户信息区（头像/昵称/角色/工作台/个人/安全/退出） | ✅ | `layouts/default.vue`: `user-entry` 下拉（工作台/个人/安全/租户/退出）、`roleName`、在线圆点 | — |
| B-04 | 租户切换器 | ✅ | `layouts/default.vue`: `tenantPickerVisible`/`switchTenant`；`utils/tenant.ts` | 系统管理员含“系统管理” |
| B-05 | 多标签（打开/关闭/其他/全部/刷新/恢复） | ✅ | `layouts/default.vue`: `createTab`/`openTab`/`closeTab`/`closeOtherTabs`/`closeAllTabs`、`TABS_KEY='cube.arco.tabs'` | 首页不可关，sessionStorage 恢复 |
| B-06 | 菜单搜索（名称/拼音/首字母，快捷入口） | ✅ | `components/MenuSearch.vue`: `filterMenus`/`menuSearchText`、快捷入口；`utils/menu.ts`: `normalizeMenuUrl` 处理 `~` 前缀 | Ctrl+K |
| B-07 | 主题/布局/语言切换与持久化 | ✅ | `stores/app.ts`: `setThemeMode`/`setLayoutMode`/`saveLayoutMode`；`components/ThemeSwitch.vue`、`LanguageSwitch.vue`；`utils/theme.ts` | 明/暗/跟随系统 + 三种布局 |
| B-08 | 403/404/加载页（401 跳登录） | ✅ | `views/error/403.vue`、`404.vue`、`429.vue`；`router/index.ts` `beforeEach` + `buildLoginLocation`；`DynamicPage` `a-spin` | 429 独立页 |
| B-09 | 响应式基础（2K/4K/平板/手机） | ✅ | `views/home/index.vue`: `a-grid` xs/sm/md/lg/xl；`views/dynamic/DynamicPage.vue`: `.form-grid` + `@media 1199.98/959.98/767`；`:scroll="{ x }"` | 流体栅格按比例扩展 |
| B-10 | 手机深度适配（抽屉/触屏/折叠屏） | ✅ | `layouts/default.vue`: `isNarrow` + `a-drawer`；`styles/tokens.css`: `@media (pointer: coarse)` 44px；`DynamicPage.syncNarrow` | 折叠屏展开按平板断点 |
| C-01 | 列表页框架（查询/工具栏/表格/分页/空加载错误/树表/只读） | ✅ | `views/dynamic/DynamicPage.vue`: `loadMeta`/`loadData`/`dataError`、`#empty` 空态 + 重试、`buildTreeRows`、`isReadOnly` | 本次修复：补表格空态 |
| C-02 | 搜索区全控件 + 折叠 + 重置 | ✅ | `components/SearchBar.vue`: `dateRange`/`numberRange`/`boolean`/`area`/`createAreaCascade`/`createLovLoader`；`handleReset` | 控件判定走共享 `resolveWidget` |
| C-03 | 表格全 ItemType/超链接/虚拟列/彩色/行底色/列宽对齐横滚 | ✅ | `components/CellValue.ts`、`DynamicPage.cellRender`/`rowClassOf`/`withMinColumnWidth`/`tableScrollX`、`utils/format.ts` | 行底色 `rowColor` |
| C-04 | 列设置（显隐/顺序/恢复/持久化/固定） | ✅ | `components/ColumnSetting.vue`、`utils/prefs.ts`: `loadColumnPrefs`/`saveColumnPrefs`/`applyColumnPrefs`、`DynamicPage.installColumnPrefs` | — |
| C-05 | 工具栏（添加/导入/导出/刷新/图表/高级/权限显隐） | ✅ | `DynamicPage`: `showAdd`/`showExport`/`showImport`/`state.canDevelop`、`customToolbar`、`toggleView` | 无权限不渲染 |
| C-06 | 导出 Excel/Csv/Json/Xml/Zip + 失败提示 | ✅ | `DynamicPage.handleExport`: `EXPORT_FORMATS`、blob、`fileNameFrom`/`extensionOfFormat` | 失败 message |
| C-07 | 导入自动识别 Excel/Csv/Json/Zip + 成败行 | ✅ | `DynamicPage.chooseImport`/`onImportFile`、`normalizeImportReport`、`importErrorRows`、`downloadImportErrors` | Zip 支持 |
| C-08 | 删除选中/删除全部（按查询条件） | ✅ | `DynamicPage.handleBatchDelete`、`canDeleteAll`（`hasBusinessConditions`）、`handleDeleteAll` + `Modal.confirm` | 条件取自当前查询 |
| C-09 | 清空表/备份/备份导出/恢复（开发模式） | ✅ | `DynamicPage.handleDevelop` + `state.canDevelop` + `Modal.confirm` | 生产后端拒绝 |
| C-10 | 操作列/批量条/批量启停/自定义批量/双击编辑 | ✅ | `DynamicPage` `#operations` + `onRowAction`、`onRowDblclick`、`batchToolbar`、`batchSetEnabled`、`openRoleAssign`（H-03） | 行主操作查看/编辑二选一，窄屏收进“更多” |
| C-11 | 统计行（同列格式/数值对齐/总计） | ✅ | `DynamicPage.statColumns`/`statValue` + `.stat-row` | 按列宽对齐 |
| C-12 | 图表 ECharts 切换/resize/释放 | ✅ | `DynamicPage.viewMode`/`toggleView`/`loadChartData`/`setChartRef`/`onChartResize`；`shouldDisposeCharts` | 空图表空态 |
| C-13 | 自定义 toolbar/字段渲染器/preset/M3 页面 | ✅ | `utils/renderers.ts`: `getFieldRenderer`/`getPageRenderer`/`getToolbarRenderer`；`DynamicPage.customPage`/`preset`/`runToolbarItem` | preset 支持 groupBy |
| D-01 | 表单/详情框架（字段集/分组/栅格/只读/单对象分流） | ✅ | `DynamicPage`: `formFields`/`formGroups`/`groupMode`、`.form-grid` 三档、`detailVisible`/`detailColumns`、`configMode` | Tabs/分组两种形态 |
| D-02 | 基础控件（文本/大文本/布尔/数字/日期/下拉/多选/密码） | ✅ | `components/FieldInput.vue`: switch/number/datetime\|date\|time/isLovWidget/textarea\|code/password | — |
| D-03 | 完整 ItemType（LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map） | ✅ | `FieldInput.vue`: area/timeSpan/isLovWidget/html\|markdown/JsonField/color/icon/image\|file/link；`isWideField` 全宽 | — |
| D-04 | 必填/fieldErrors/只读/说明/保存反馈/未保存确认 | ✅ | `DynamicPage.submitForm`（`validateFields`/`formatFieldErrors`/`ApiError.fieldErrors`）、`confirmCloseForm`、`hintOf`/`isReadOnlyField` | 保存成功/失败 message |
| D-05 | 附件上传/预览/下载/回填 | ✅ | `FieldInput` `image\|file` + `components/UploadField.vue`；`DynamicPage` 详情图片/附件下载链接 | 大小/类型提示 |
| D-06 | 单对象配置页（读取/编辑/保存/设置中心） | ✅ | `DynamicPage.configMode`/`loadConfigData`/`saveConfig`；`views/admin/settings.vue`: 5 单对象 + 4 列表 | — |
| E-01 | 工作台渲染（KPI/卡片/监控/快捷/个人/系统） | ✅ | `views/home/index.vue`: `createWorkbenchLoader`/`buildWorkbenchView`/`appendMonitorPoint`、KPI/监控/快捷入口/个人卡片 | — |
| E-02 | 卡片布局（拖动/隐藏/恢复/保存/重置） | ✅ | `views/home/index.vue`: `createWidgetLayoutLoader`/`mergeWidgetsWithLayout`/`moveWidget`、`onDragStart`/`onDropOn`、`hiddenWidgets`、`saveLayoutChanges`/`resetLayoutChanges` | — |
| E-03 | AI 诊断入口（已废弃，禁止恢复） | 🚫 已废弃 / 已移除 | `views/home/index.vue` 无独立诊断按钮、卡片或专用 SSE 调用（原 `aiEnabled`/`startDiagnose`/`diagnoseLog` 与 `/api/Admin/Index/AiDiagnose` 已清理）；单测 `workbench-ai-diagnose` 防回归 | 2026-12-28 复核：已废弃并移除，禁止恢复；系统健康诊断由 `components/AiAssistant.vue` 的「系统诊断」快捷指令经 `/Ai/AiChat` 承接（I-01） |
| F-01 | 铃铛（未读数/最近消息/查看全部） | ✅ | `components/NotifyBell.vue`: 未读数/最近/已读/全部已读 | — |
| F-02 | 消息中心（分类/已读/时间/关键字/偏好） | ✅ | `views/notify/index.vue`: 分类/已读/时间/关键字、`markRead`/`markAllRead`/`remove`/`handle`、`preferences` | 三栏布局 |
| F-03 | SSE 实时流 + 断线重连 + 轮询兜底 | ✅ | `utils/notifyStream.ts`、`utils/notify.ts`: `fetchStreamTicket`/`fetchIncremental`、`utils/sse.ts` | 一次性 ticket |
| F-04 | 移动端推送设备注册/注销 | ✅ | `views/notify/index.vue`: `registerDeviceAction`/`unregisterDeviceAction`；`utils/notify.ts`: `registerDevice`/`unregisterDevice` | — |
| G-01 | 个人中心（头像/显示名/角色/在线/登录次数/上次登录/IP/注册时间） | ✅ | `views/account/profile.vue`: `account.logins`/`lastLogin`/`lastLoginIp`/`registerTime`、头像上传 | — |
| G-02 | 改密/绑定换绑邮箱手机/第三方绑定解绑 | ✅ | `views/account/security.vue`: `changePassword`/`verifyContact`/`sendCode`/`binds`/`unbind`/`/Sso/Bind` | — |
| G-03 | MFA 管理（开关/状态）+ 关闭账号 | ✅ | `views/account/security.vue`: `mfaStatus`/`mfaSetup`/`mfaActivate`/`mfaDisable`/`closeAccount` | 按 mfaAvailable 显示 |
| H-01 | 通用实体页（列表/表单/树表/只读按 meta） | ✅ | `views/dynamic/DynamicPage.vue`；`:type+` 路由；`buildTreeRows`/`isReadOnly` | — |
| H-02 | 角色权限树（菜单树 + 权限位 + 保存） | ✅ | `views/admin/permission.vue`: `/api/Admin/Role/PermissionTree`、`SavePermission`、父级联动/半选 | — |
| H-03 | 用户角色分配（主角色 + 角色组） | ✅ | `DynamicPage` `/Admin/User` 批量条：`openRoleAssign`/`saveRoles`（PUT `/api/Admin/User`） | 主角色 + 角色组 |
| H-04 | 设置中心（5 单对象 + 4 列表） | ✅ | `views/admin/settings.vue`: `singleItems`(5)/`listItems`(4) | — |
| H-05 | 文件管理（浏览/上传/下载/压缩/解压/复制/移动/删除） | ✅ | `views/admin/files.vue`；`router/index.ts`: `Admin/File` → `/admin/files` | 本次修复：菜单路径映射 |
| H-06 | 数据库/模型/值集/作业/部件/通知发送 | ✅ | 新增 `views/admin/database.vue`、`lov.vue`、`widgets.vue`、`notify-send.vue`；model/jobs 复用 `DynamicPage`；`router/index.ts` 映射 `/Admin/Db`、`/Admin/Lov`、`/Cube/Widget`、`/Admin/NotificationSend` | 本次修复：补 4 个专用页 |
| H-07 | 特殊页降级（无 meta 不白屏/404） | ✅ | `DynamicPage.metaError` `a-result` 降级（返回/接口清单/复制诊断）+ `views/admin/tools.vue` 工具入口 | 本次调整：专用页不再走降级 |
| I-01 | AI 助手（开关/SSE/上下文/系统诊断快捷指令/表单桥/Markdown/Mermaid） | ✅ | `components/AiAssistant.vue`（`enabled`、`quickActions`、`/Ai/AiChat`、`/Ai/OperationResult`）、`utils/aiContext.ts`/`aiFormBridge.ts`/`aiMarkdown.ts`/`mermaidRenderer.ts` | 「系统诊断」快捷指令经 `/Ai/AiChat` 承接系统健康诊断 |
| J-01 | 全页面多语言 + 后端下发 + RTL | ✅ | `utils/i18n.ts`（语义键 + 中文源文，11 语选项）、`utils/language.ts`: `applyLanguage`/`languageHeaders`；`App.vue`: `a-config-provider :locale` 映射 Arco 11 语言包 | 本次修复：组件库内置文案随语言切换；`html dir=rtl` |
| J-02 | 加载/空/错误/重试/反馈/危险确认/权限显隐 | ✅ | `DynamicPage`: `a-spin`/`loading`、`#empty` + 重试、`dataError` + 重试按钮、`Message`/`Modal.confirm`、`showAdd...` | 本次修复：补表格空态 |
| J-03 | 401/403/429 + 令牌只走 Authorization + SSE ticket | ✅ | `api/index.ts`: `additionalRequestHeaders` + 429 拦截提示、`Authorization`；`views/error/429.vue`；`utils/notify.ts`: `fetchStreamTicket`（票据 60s，一连接一票） | 401 共享层触发 `cube:unauthorized` 跳登录 |
| J-04 | XSS 清理 + 上传类型/大小限制提示 | ✅ | `utils/xss.ts`: `sanitizeHtml`；`utils/markdown.ts`；`utils/mermaidRenderer.ts`；`utils/upload.ts`: `validateUpload`/`UPLOAD_LIMITS`/`acceptOf` | 上传前按类型/大小拦截 |
| J-05 | 设计稿与主题 token 体系 | ✅ | 新增 `styles/tokens.css`: 品牌/语义色/字号/间距/圆角/深色覆盖；`main.ts` 引入；`layouts`/`DynamicPage` 使用 `--cube-*` | 本次修复：补设计令牌 |
