# TDesign 皮肤 · 《皮肤功能清单》60 条逐条取证

> 日期：2026-12-04
> 2026-12-28 更新：独立 AI 诊断（E-03）已废弃并移除，禁止恢复；系统健康诊断统一由 AI 助手内的「系统诊断」快捷指令承接。
> 仓库：`C:\X\NewLife.Cube.TDesign`（`NewLife.Cube.TDesign/web`）
> 方法：逐条对照 `Doc/UI设计/皮肤功能清单.md` §3 与 §5.5；证据只取皮肤 `web/src` 内的真实实现，不以共享包代证。
> 本轮修复：J-01（新增 `utils/i18n.ts` + 1155 条词表 + 全局 `$t`，模板/静态消息全部走词表）；H-06（新增 `views/admin/tools.vue` 数据库结构与值集页）。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录页与能力开关 | ✅ | `views/login/index.vue:getLoginConfig/handlePasswordLogin/showCaptcha`、`utils/authResult.ts:AuthOutcomeKind('rateLimited'\|'captcha')` | 密码/短信/邮箱页签由 `login.*` 开关控制；429 与验证码提示在 `handleLogin` 分流 |
| A-02 | 注册页 | ✅ | `views/login/register.vue:tabList/sendCode/register(category)` | 按 `register.password/sms/mail` 生成页签；注册后提示激活 |
| A-03 | 找回密码 | ✅ | `views/login/forgot-password.vue:onSendCode/resetPassword/channel` | 按账号格式选短信/邮件，两步重置 |
| A-04 | 账号激活 | ✅ | `views/activate/index.vue:activateByLink/activateByCode/sendActivateCode` | 链接 token + 验证码两条路径，含重发 |
| A-05 | MFA 登录 | ✅ | `views/login/index.vue:mfaToken/mfaCode/api.user.mfaVerify`、`utils/authResult.ts:extractMfaToken` | `code=-7` 在 catch 中分流到 MFA 面板 |
| A-06 | OAuth 回跳注册 | ✅ | `views/login/register.vue:oauthMode/getOAuthPendingInfo/category:'oauth'` | 预填信息 + oauth 绑定注册 |
| A-07 | SSO/OIDC | ✅ | `views/login/index.vue:oauthProviders/oauthLogin→/Sso/Login/{name}`、`main.ts:extractTokenFromHash` | 回跳 `#token=` 落库后清理地址栏 |
| A-08 | 退出登录 | ✅ | `layouts/default.vue:handleLogout`、`stores/user.ts:createPiniaAuthStore(api,'user')` | 清标签与令牌后回 `/login` |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/default.vue:layout-side/layout-top/layout-mix、t-aside(232/64)、MenuTree`、`components/AppSettings.vue:setLayout` | 三布局 + 侧栏折叠 + 多级菜单展开 |
| B-02 | 菜单渲染与面包屑 | ✅ | `components/MenuTree.vue:visible/labelOf/iconOf`、`utils/menu.ts:filterMenus/findMenuChain/resolveMenuIcon`、`layouts/default.vue:navigateTo(newWindow)/breadcrumb` | 权限过滤由 `/Cube/MenuTree` 下发，皮肤处理 visible/newWindow/图标/高亮 |
| B-03 | 用户信息区 | ✅ | `layouts/default.vue:header-user(userInfo.avatar/displayName/roleName)、userDropdown` | 工作台/个人资料/安全设置/系统管理/退出 |
| B-04 | 租户切换器 | ✅ | `components/TenantSwitcher.vue`、`utils/tenant.ts:tenantHeaders`、`stores/app.ts` | 切换后刷新并带 `X-Tenant` |
| B-05 | 多标签 | ✅ | `layouts/default.vue:createTab/openTab/closeTab/closeOtherTabs/closeAllTabs、refreshCurrentTab、sessionStorage(TABS_KEY)` | 首页不可关，刷新只重挂视图 |
| B-06 | 菜单搜索/拼音 | ✅ | `utils/menu.ts:filterMenus(pinYin/initials)/filterQuickMenus(~)`、`components/MenuSearch.vue` | Ctrl+K 打开，`~` 根菜单不参与 |
| B-07 | 主题/布局/语言 | ✅ | `components/AppSettings.vue:setThemeMode/setLayout/setDensity`、`utils/theme.ts:applyDarkMode`、`utils/language.ts:saveLanguage/applyHtmlLanguage` | 主题/布局/密度持久化；语言切换后刷新 |
| B-08 | 403/404/加载页 | ✅ | `views/error/403.vue/404.vue/429.vue/500.vue`、`components/StatusPage.vue`、`router/index.ts:PUBLIC_PATHS` | 401 由 `api/index.ts:onUnauthorized` 跳登录 |
| B-09 | 响应式基础 | ✅ | `App.vue:--cube-content-max(1440/1840/2080)`、`layouts/default.vue:syncResponsive(992)/@media(992/700)`、`App.vue:.cube-table-scroll` | 1920/2400 提高内容上限；窄屏表格横滚 |
| B-10 | 手机深度适配 | ✅ | `layouts/default.vue:t-drawer(mobileMenu)/toggleSidebar`、`@media(max-width:700px)` 隐藏用户名与角色 | 抽屉菜单 + 工具条可操作 |
| C-01 | 列表页框架 | ✅ | `views/dynamic/DynamicPage.vue:PageLogic/loadMeta/loadData/t-skeleton/t-empty/dataError重试/tree` | 查询区+工具栏+表格+分页；空/加载/错误齐全 |
| C-02 | 搜索区控件 | ✅ | `components/SearchBar.vue`、`utils/search.ts`、`DynamicPage.vue:handleSearch/handleReset` | 关键字/布尔/枚举单选多选/数据源/日期区间/LOV/地区 |
| C-03 | 表格列与 ItemType | ✅ | `DynamicPage.vue:columns/cellRender`、`utils/format.ts:formatCell/formatStatValue`、`utils/renderers.ts` | 超链接/虚拟列/彩色文字/行底色/列宽/对齐/横滚 |
| C-04 | 列设置 | ✅ | `components/ColumnSetting.vue`、`utils/prefs.ts:applyColumnPrefs/saveColumnPrefs/loadColumnPrefs` | 显隐/顺序/恢复默认/本地持久化 |
| C-05 | 工具栏与权限显隐 | ✅ | `DynamicPage.vue:showAdd/showEdit/showDelete/showExport/showImport/state.canDevelop/customToolbar` | 按权限位与 `pageSetting.enableToolbar` 显隐 |
| C-06 | 导出多格式 | ✅ | `DynamicPage.vue:handleExport/EXPORT_FORMATS/exportOptions`、`api/index.ts:createCubeApi` | Excel/Csv/Json/Xml/Zip，带当前查询条件 |
| C-07 | 导入多格式 | ✅ | `DynamicPage.vue:onImportFile/normalizeImportReport/downloadImportErrors/importResult` | 一个入口识别 Excel/Csv/Json/Zip，展示成功/失败行 |
| C-08 | 删除选中/删除全部 | ✅ | `DynamicPage.vue:confirmBatchDelete/handleBatchDelete/confirmDeleteAll/deleteAllEnabled(hasConditions)` | 无条件禁用；条件取当前查询参数 |
| C-09 | 清空/备份/恢复 | ✅ | `DynamicPage.vue:developOptions/handleDevelop、state.canDevelop` | 仅开发模式 + 系统管理员，二次确认 |
| C-10 | 操作列与批量条 | ✅ | `DynamicPage.vue:operationCell/handleDelete/handleRestore/confirmBatchEnable/onRowDblclick/selectedToolbar` | 查看/编辑二选一、删除/恢复 + 批量启停删 + 自定义批量 |
| C-11 | 统计行 | ✅ | `DynamicPage.vue:statData/statValue/statCellStyle/isPkField`、`utils/format.ts:formatStatValue` | 主键列显示“总计”，按 ItemType 格式化 |
| C-12 | 图表 | ✅ | `DynamicPage.vue:toggleView/loadChartData/setChartRef/onChartResize/shouldDisposeCharts` | 表格/图表切换，切回释放实例 |
| C-13 | 自定义 toolbar/渲染器/preset | ✅ | `DynamicPage.vue:customToolbar/runToolbarItem/onActionFile`、`utils/presets.ts:registerAppPresets`、`utils/renderers.ts` | 链接/请求/上传 + 字段/工具栏渲染器 + preset |
| D-01 | 表单与详情框架 | ✅ | `DynamicPage.vue:formFields/formGroups/openAdd/openEdit/openDetail/configMode` | `addForm/editForm/detailForm` 字段集、分组、三列栅格 |
| D-02 | 基础控件 | ✅ | `components/FieldInput.vue:widget 分支(text/textarea/switch/number/date/select/multiSelect/password)`、`utils/modelField.ts` | 控件属性与只读态由字段元数据驱动 |
| D-03 | 完整 ItemType | ✅ | `FieldInput.vue:area/timeSpan/lov/file/image/html/markdown/json/icon`、`utils/lov.ts:optionsFromDataSource`、`components/AreaSearchInput.vue` | 宽字段跨整行；地区级联与 LOV 数据源 |
| D-04 | 校验/fieldErrors/未保存确认 | ✅ | `DynamicPage.vue:isRequired/formErrors/formatFieldErrors/ApiError.fieldErrors/formDirty/requestCloseForm/onBeforeUnload` | 必填逐字段提示，服务端字段错误回填，关闭前确认 |
| D-05 | 附件上传/预览/下载 | ✅ | `FieldInput.vue:upload(api.page.uploadFile)/图片预览/附件下载`、`DynamicPage.vue:detailLink` | `/Cube/Image`、`/Cube/File` 回填 |
| D-06 | 单对象配置页 | ✅ | `DynamicPage.vue:configMode/loadConfigData/saveConfig`、`views/admin/settings.vue:loadMeta/save` | 设置中心复用同一配置渲染 |
| E-01 | 工作台渲染 | ✅ | `views/home/index.vue:createWorkbenchView/buildWorkbenchView/appendMonitorPoint` | KPI/内容卡/监控曲线/快捷入口/系统信息 |
| E-02 | 卡片布局保存 | ✅ | `views/home/index.vue:createWidgetLayoutLoader/mergeWidgetsWithLayout/moveWidget/buildWidgetLayout/hiddenWidgets` | 拖动排序、隐藏/恢复、保存/重置 |
| E-03 | AI 诊断（已废弃） | 已移除 | 已删除 `components/AiDiagnose.vue`、`views/home/index.vue` 挂载与专用 SSE/文案；系统健康诊断改由 `components/AiAssistant.vue:quickActions` 的「系统诊断」快捷指令承接 | 不提供独立 AI 诊断入口、卡片、弹窗、抽屉或专用 SSE 调用；禁止恢复 |
| F-01 | 通知铃铛 | ✅ | `components/NotificationBell.vue`、`stores/notification.ts:recent/unread` | 未读数 + 最近消息 + 查看全部 |
| F-02 | 消息中心 | ✅ | `views/notify/index.vue:markRead/markAllRead/remove/preferences、category/keyword 筛选` | 分类/已读/时间/关键字 + 偏好 |
| F-03 | SSE 实时流 | ✅ | `stores/notification.ts:POST /Notify/StreamTicket→EventSource(/Notify/Stream)/reconnectCount/startPolling` | 断线退避重连，失败降级 60 秒轮询 |
| F-04 | 设备注册/注销 | ✅ | `stores/notification.ts:registerDevice/unregisterDevice`、`views/notify/index.vue` | 令牌 + 平台 |
| G-01 | 个人中心 | ✅ | `views/account/profile.vue:profile/logins/lastLogin/lastLoginIP/registerTime/online` | 头像、显示名、角色齐全 |
| G-02 | 改密/绑定 | ✅ | `views/account/security.vue:verifyContact/changePassword/binds/unbind` | 邮箱/手机验证与换绑、第三方绑定解绑 |
| G-03 | MFA 管理/关闭账号 | ✅ | `views/account/security.vue:startMfaSetup/mfaActivate/mfaDisable/closeAccount` | 启用/关闭/二维码/备用码 |
| H-01 | 通用实体页 | ✅ | `views/dynamic/DynamicPage.vue`（全部由 `/meta` 驱动，含树表/只读） | 列表/表单/详情统一渲染 |
| H-02 | 角色权限树 | ✅ | `views/admin/role-permission.vue:/Admin/Role/PermissionTree、SavePermission` | 菜单树 × 权限位，半选父级 |
| H-03 | 用户角色分配 | ✅ | `views/admin/user-roles.vue:api.page.update('/Admin/User',{roleId,roleIds})` | 主角色 + 角色组 |
| H-04 | 设置中心 | ✅ | `views/admin/settings.vue:entries/loadMeta/save` | 5 单对象 + 4 列表型配置 |
| H-05 | 文件管理 | ✅ | `views/admin/files.vue:Upload/Download/Delete/Mkdir/Rename/Compress/Decompress/Copy/Paste/Move` | 浏览/下载/压缩/解压/复制/移动全量 |
| H-06 | 数据库/值集/作业/部件/通知 | ✅ | `views/admin/tools.vue:loadDatabases/loadSchema/runDbAction/loadLov`、`views/admin/notification-send.vue`、`/Cube/CronJob`、`/Cube/Widget` | **本轮新增**系统工具页；作业/部件走实体页 |
| H-07 | 无 meta 降级 | ✅ | `DynamicPage.vue:metaError「页面暂不支持」+ reloadMeta/copyAddress`、`router/index.ts:NotFound` | 不白屏、不 404 |
| I-01 | AI 助手 | ✅ | `components/AiAssistant.vue`、`utils/aiChat.ts`、`utils/aiFormBridge.ts`、`utils/aiMarkdown.ts`/`mermaidRenderer.ts` | SSE 对话、页面上下文、表单桥接、Markdown/Mermaid；内置「系统诊断」快捷指令 |
| J-01 | 全页面多语言 | ✅ | `utils/i18n.ts:translate/setLocale/dictionarySize`、`i18n/dict.ts`（1155 条）、`i18n/index.ts:setupI18n`、`utils/language.ts:applyHtmlLanguage(RTL)`、`components/LanguageSwitch.vue` | **本轮补齐**：模板文本/静态消息全部 `$t`，后端菜单/字段随 `Accept-Language`；E2E 断言静态按钮切换 |
| J-02 | 状态/反馈/确认/权限显隐 | ✅ | `DynamicPage.vue:t-skeleton/t-empty/t-alert(重试)/openDanger/confirmDanger`、`components/StatusPage.vue`、`MessagePlugin`、`showX 权限计算` | 危险操作二次确认，权限按钮显隐 |
| J-03 | 401/403/429/令牌/SSE ticket | ✅ | `api/index.ts:onUnauthorized/onResponseError(403/429)`、`stores/notification.ts:StreamTicket`、`main.ts:extractTokenFromHash` | 令牌仅 Authorization，SSE 一次性 ticket |
| J-04 | XSS 与上传限制 | ✅ | `utils/sanitize.ts:sanitizeHtml/escapeHtml/markdownToSafeText/validateUpload`、`utils/mermaidRenderer.ts` | HTML/Markdown/Mermaid 净化，上传类型/大小提示 |
| J-05 | 设计先行与 token | ✅ | `App.vue:--cube-radius/--cube-content-max/密度与焦点环`、`utils/uiPrefs.ts:LayoutMode/density`、TDesign 语义变量 | 3/6px 两档圆角、1px 边框分层、2K/4K 上限；禁默认堆组件 |

## 统计

| 判定 | 数量 |
|---|---:|
| ✅ | 59 |
| 已废弃/已移除 | 1 |
| N/A | 0 |
| ❌/⚠️ 未修复 | 0 |

（完）
