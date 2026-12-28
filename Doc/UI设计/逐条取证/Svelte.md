# Svelte 皮肤 · 《皮肤功能清单》60 条逐条取证

> 日期：2026-12-04
> 仓库：`C:\X\NewLife.Cube.Svelte`（`NewLife.Cube.Svelte/web`）
> 方法：逐条对照 `Doc/UI设计/皮肤功能清单.md` §3 与 §5.5；证据只取皮肤 `web/src` 内的真实实现，不以共享包代证。
> 本轮修复：J-01（登录页品牌文案补入词表，`$t` 覆盖最后 1 处静态文案）。
> 本轮变更（2026-12-28）：独立 AI 诊断（E-03）已废弃并移除，禁止恢复；工作台不再提供独立入口、弹窗或专用 SSE，系统健康诊断统一由 AI 助手内的「系统诊断」快捷指令承接。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录页与能力开关 | ✅ | `routes/login/+page.svelte:loginConfig/sendCode/captcha/sendCodeCaptcha` | 密码/短信/邮箱页签，限流与验证码错误提示 |
| A-02 | 注册页 | ✅ | `routes/register/+page.svelte:sendCode/register(category)/requireMailVerify` | 用户名/手机/邮箱注册，注册后提示激活 |
| A-03 | 找回密码 | ✅ | `routes/forgot-password/+page.svelte:sendCode/resetPassword/channel` | 按账号格式选短信/邮件，两步重置 |
| A-04 | 账号激活 | ✅ | `routes/activate/+page.svelte:activateByLink/activateByCode/sendActivateCode` | 链接 + 验证码 + 重发 |
| A-05 | MFA 登录 | ✅ | `routes/login/+page.svelte:mfaToken/verifyMfa` | `-7` 分流 MFA，备用码 |
| A-06 | OAuth 回跳注册 | ✅ | `routes/register/+page.svelte:oauthToken/getOAuthPendingInfo/category` | 预填信息 + 绑定注册 |
| A-07 | SSO/OIDC | ✅ | `routes/login/+page.svelte:oauthLogin→/Sso/Login/{name}` | 已绑定直接登录，未绑定进注册 |
| A-08 | 退出登录 | ✅ | `lib/components/UserMenu.svelte:handleLogout`、`lib/stores/user.ts:logout` | 清状态后回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `routes/+layout.svelte:layoutMode/setLayout/collapsed、SideMenu/TopMenu` | side/top/mix 三布局 + 折叠 + 多级 |
| B-02 | 菜单渲染与面包屑 | ✅ | `lib/utils/menu.ts:filterMenus/findMenuChain/menuHref`、`lib/components/Breadcrumb.svelte`、`SideMenu.svelte:visible/newWindow/icon` | 权限过滤由菜单接口下发 |
| B-03 | 用户信息区 | ✅ | `lib/components/UserMenu.svelte:avatar/displayName/roleName/工作台/个人中心/安全中心/退出` | 含租户切换 |
| B-04 | 租户切换器 | ✅ | `UserMenu.svelte:tenants/switchTenant(reload)`、`lib/utils/tenant.ts` | 切换后刷新 |
| B-05 | 多标签 | ✅ | `routes/+layout.svelte:createTab/openTab/closeTab/closeOtherTabs/closeAllTabs/TABS_KEY` | 首页不可关、持久化恢复 |
| B-06 | 菜单搜索/拼音 | ✅ | `lib/components/MenuSearch.svelte`、`lib/utils/menu.ts:pinYin/initials` | Ctrl+K，`~` 根菜单过滤 |
| B-07 | 主题/布局/语言 | ✅ | `lib/stores/app.ts:setLayout/setTheme/darkMode`、`LanguageSwitch.svelte`、`lib/utils/i18n.ts:applyLanguage` | 主题/布局/语言持久化 |
| B-08 | 403/404/加载页 | ✅ | `lib/components/StatePage.svelte`、`routes/+error.svelte`、`lib/api.ts:onUnauthorized` | 401 跳登录；403/404/429/500 均有 |
| B-09 | 响应式基础 | ✅ | `routes/+layout.svelte:isNarrow/shouldAutoCollapseSidebar/innerWidth、@media(max-width:640px)`、Tailwind 断点 | 窄屏折叠 + 表格横滚 |
| B-10 | 手机深度适配 | ✅ | `routes/+layout.svelte:mobileOpen 抽屉/遮罩/关闭` | 抽屉菜单 + 触屏可达 |
| C-01 | 列表页框架 | ✅ | `routes/[...type]/+page.svelte:loadMeta/loadData/metaError/initializing`、`StatePage` | 查询区+工具栏+表格+分页 |
| C-02 | 搜索区控件 | ✅ | `lib/components/SearchField.svelte`、`lib/utils/search.ts:buildSearchParams` | 关键字/布尔/枚举/数据源/日期区间/LOV/地区 |
| C-03 | 表格列与 ItemType | ✅ | `routes/[...type]/+page.svelte:renderKind/cellClass/columnWidth`、`lib/utils/format.ts` | badge/progress/boolean/icon/html/markdown/image/file/color/link 等 |
| C-04 | 列设置 | ✅ | `lib/components/ColumnSetting.svelte`、`lib/utils/prefs.ts:saveColumnPrefs/loadColumnPrefs` | 显隐/顺序/固定/恢复默认 |
| C-05 | 工具栏与权限显隐 | ✅ | `routes/[...type]/+page.svelte:canExport/canImport/canDevelop/showToolbar` | 权限位 + `enableToolbar` |
| C-06 | 导出多格式 | ✅ | `+page.svelte:handleExport`、`lib/utils/download.ts:saveBlob` | Excel/Csv/Json/Xml/Zip，带查询条件 |
| C-07 | 导入多格式 | ✅ | `+page.svelte:handleImport/importResult`、`lib/utils/importResult.ts` | Excel/Csv/Json/Zip，展示成功/失败行 |
| C-08 | 删除选中/删除全部 | ✅ | `+page.svelte:showDeleteAll/deleteAllConfirmWord/handleDeleteAll/page.deleteAll` | 有条件才可删全部 |
| C-09 | 清空/备份/恢复 | ✅ | `+page.svelte:canDevelop/showDevelopConfirm/developAction` | 开发模式 + 系统管理员 |
| C-10 | 操作列与批量条 | ✅ | `+page.svelte:showBatchConfirm/rowMenuKey/handleRestore/runToolbarItem` | 查看/编辑二选一、删除/恢复 + 批量 |
| C-11 | 统计行 | ✅ | `+page.svelte:statData/pageStat`、`lib/utils/stat.ts:computeClientStat` | 主键列“总计”，按类型格式化 |
| C-12 | 图表 | ✅ | `+page.svelte:viewMode/chartList/loadChartData/toggleView` | 表格/图表切换 |
| C-13 | 自定义 toolbar/渲染器/preset | ✅ | `+page.svelte:getPagePreset/applyFieldPreset/customRenderers/renderKind(field.view)` | preset 注册表 + `/meta.ui.preset` 双通道；toolbar 链接/请求/上传；虚拟列渲染器 |
| D-01 | 表单与详情框架 | ✅ | `+page.svelte:formData/formErrors/openAdd/openEdit/showDetail` | 新增/编辑/详情 + 配置页分流 |
| D-02 | 基础控件 | ✅ | `lib/components/FieldInput.svelte`（text/textarea/switch/number/date/select/multi/password） | 由字段元数据驱动 |
| D-03 | 完整 ItemType | ✅ | `FieldInput.svelte:area/timeSpan/lov/file/image/html/markdown/json/icon`、`lib/utils/lookup.ts` | 宽字段跨整行 |
| D-04 | 校验/fieldErrors/未保存确认 | ✅ | `+page.svelte:formErrors/formSnapshot/showUnsavedConfirm/confirmCloseForm`、`lib/utils/form.ts:validateRequiredFields` | 必填 + 服务端 fieldErrors + 关闭确认 |
| D-05 | 附件上传/预览/下载 | ✅ | `lib/utils/upload.ts:checkUpload/saveBlob`、`FieldInput.svelte` 图片/附件分支 | 类型/大小限制 |
| D-06 | 单对象配置页 | ✅ | `+page.svelte:configMode/loadConfigData/saveConfig`、`routes/admin/settings/+page.svelte` | 5 单对象 + 4 列表型 |
| E-01 | 工作台渲染 | ✅ | `routes/+page.svelte:buildWorkbenchView/appendMonitorPoint` | KPI/内容卡/监控/快捷入口/系统信息 |
| E-02 | 卡片布局保存 | ✅ | `routes/+page.svelte:createWidgetLayoutLoader/mergeWidgetsWithLayout/moveWidget/saveLayoutChanges/resetLayoutChanges` | 拖动、隐藏恢复、保存重置 |
| E-03 | AI 诊断（独立入口） | ⛔ 已废弃并移除 | `lib/components/AiAssistant.svelte:quickActions`（保留「🩺 系统诊断」快捷指令） | 独立按钮、弹窗、SSE、状态与专用文案已删除，禁止恢复；系统健康诊断统一由 AI 助手承接 |
| F-01 | 通知铃铛 | ✅ | `lib/components/NotifyBell.svelte`、`lib/stores/notify.ts:count/recent` | 未读数 + 最近消息 |
| F-02 | 消息中心 | ✅ | `routes/notify/+page.svelte:markRead/markAllRead/preferences/devices`、`lib/utils/notify.ts` | 分类/关键字/偏好 |
| F-03 | SSE 实时流 | ✅ | `lib/utils/notify.ts:fetchNotifyStreamTicket/buildNotifyStreamUrl`、`lib/stores/notify.ts` | ticket + 重连 + 轮询兜底 |
| F-04 | 设备注册/注销 | ✅ | `lib/utils/notify.ts:registerNotifyDevice/unregisterNotifyDevice`、`notify/+page.svelte:devices` | 令牌 + 平台 |
| G-01 | 个人中心 | ✅ | `routes/account/profile/+page.svelte:profile/logins/lastLogin/lastLoginIP/registerTime/online` | 头像/显示名/角色 |
| G-02 | 改密/绑定 | ✅ | `routes/account/security/+page.svelte:verifyContact/changePassword/binds/unbind` | 邮箱/手机验证换绑、第三方绑定 |
| G-03 | MFA 管理/关闭账号 | ✅ | `security/+page.svelte:startMfaSetup/mfaActivate/mfaDisable/closeAccount` | 二维码/备用码 |
| H-01 | 通用实体页 | ✅ | `routes/[...type]/+page.svelte`（`/meta` 驱动，树表/只读/详情） | 全实体统一渲染 |
| H-02 | 角色权限树 | ✅ | `routes/admin/role/+page.svelte:/Admin/Role/PermissionTree、SavePermission` | 菜单 × 权限位 |
| H-03 | 用户角色分配 | ✅ | `routes/[...type]/+page.svelte` 渲染 User 表单“角色/角色组”、`lib/utils/form.ts:buildSubmitData` | E2E `form-fields.spec.ts` 断言主角色单选 + 角色组多选提交 |
| H-04 | 设置中心 | ✅ | `routes/admin/settings/+page.svelte:entries(kind:object/list)` | 5 单对象 + 4 列表型 |
| H-05 | 文件管理 | ✅ | `routes/admin/files/+page.svelte:Mkdir/Rename/Compress/Decompress/Copy/Paste/Move/Upload/Download` | 全量操作 + 二次确认 |
| H-06 | 数据库/值集/作业/部件/通知 | ✅ | `routes/admin/tools/+page.svelte:loadDatabases/loadSchema/loadLov/loadNotify`、CronJob/Widget 实体入口 | 数据库表/实体/差异 + 值集 + 通知 |
| H-07 | 无 meta 降级 | ✅ | `routes/[...type]/+page.svelte:metaError「页面暂不支持」`、`StatePage.svelte` | 不白屏、不 404，可重试 |
| I-01 | AI 助手 | ✅ | `lib/components/AiAssistant.svelte`、`lib/utils/aiChat.ts/aiFormBridge.ts/aiMarkdown.ts/mermaidRenderer.ts` | SSE 对话、上下文、表单桥接、Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `lib/utils/i18n.ts:translate/$t/applyLanguage/DICT`、`lib/components/LanguageSwitch.svelte` | **本轮补齐**最后 1 处登录品牌文案；菜单/字段由 Accept-Language 下发；RTL |
| J-02 | 状态/反馈/确认/权限显隐 | ✅ | `StatePage.svelte`、`lib/components/ToastHost.svelte`、`lib/stores/toast.ts`、`canAdd/canEdit/canDelete` | 加载/空/错误/重试 + 危险确认 + 权限 |
| J-03 | 401/403/429/令牌/SSE ticket | ✅ | `lib/api.ts:onUnauthorized/403/429 events`、`lib/utils/notify.ts:fetchNotifyStreamTicket` | 令牌仅 Authorization |
| J-04 | XSS 与上传限制 | ✅ | `lib/utils/sanitize.ts:sanitizeHtml/sanitizeByRegex/sanitizeFilename`、`lib/utils/upload.ts:MAX_*` | HTML/Markdown/Mermaid 净化 + 上传限制 |
| J-05 | 设计先行与 token | ✅ | `app.css::root/[data-theme=dark](--bg/--text/--border/--radius/--shadow)`、`routes/+layout.svelte` 组件规范 | 统一配色/圆角/字体/间距 |

## 统计

| 判定 | 数量 |
|---|---:|
| ✅ | 59 |
| ⛔ 已废弃并移除 | 1 |
| N/A | 0 |
| ❌/⚠️ 未修复 | 0 |

（完）
