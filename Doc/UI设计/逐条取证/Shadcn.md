# Shadcn 皮肤 · 《皮肤功能清单》60 条逐条取证

> 日期：2026-12-04
> 仓库：`C:\X\NewLife.Cube.Shadcn`（`NewLife.Cube.Shadcn/web`）
> 方法：逐条对照 `Doc/UI设计/皮肤功能清单.md` §3 与 §5.5；证据只取皮肤 `web/src` 内的真实实现，不以共享包代证。
> 本轮结论：独立 AI 诊断（E-03）已废弃并移除，禁止恢复；其余 59 条 ✅，未发现需要修复的 ❌/⚠️。
> 2026-12-28 更新：E-03 工作台入口、`components/ai/AiDiagnoseDialog.tsx`、`lib/diagnose.ts` 与专用文案已删除；系统健康诊断统一由 AI 助手「系统诊断」快捷指令承接。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录页与能力开关 | ✅ | `pages/login/Login.tsx:getLoginConfig/handleLogin/parseAuthError/captchaRequired`、`components/CaptchaField.tsx:useCaptcha` | 密码/短信/邮箱页签由 `login.*` 控制，含限流与验证码提示 |
| A-02 | 注册页 | ✅ | `pages/login/Register.tsx:enableSmsRegister/enableMailRegister/sendCode/register(category)` | 用户名/手机/邮箱/OAuth 四种注册 |
| A-03 | 找回密码 | ✅ | `pages/login/ForgotPassword.tsx:sendCode/resetPassword/channel` | 按账号格式选短信/邮件，两步重置 |
| A-04 | 账号激活 | ✅ | `pages/activate/Activate.tsx:activateByLink/activateByCode/sendActivateCode` | 链接 + 验证码 + 重发 |
| A-05 | MFA 登录 | ✅ | `pages/login/Login.tsx:mfaToken/mfaCode/api.user.mfaVerify`、`lib/sse.ts:extractMfaToken` | `-7` 分流 MFA，备用码提示 |
| A-06 | OAuth 回跳注册 | ✅ | `pages/login/Register.tsx:oauthToken/getOAuthPendingInfo/category:'oauth'` | 预填信息 + 绑定注册 |
| A-07 | SSO/OIDC | ✅ | `pages/login/Login.tsx:ssoProviders/thirdPartyProviders/goOAuth(/Sso/Login/{name})` | SSO 与第三方分组展示，回跳已绑定即登录 |
| A-08 | 退出登录 | ✅ | `layouts/Layout.tsx:handleLogout`、`stores/user.ts`（`logout`） | 清理令牌与状态后回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/Layout.tsx:layout(side/top)/collapsed/toggleCollapse、SidebarItems(递归多级)` | 左右/上下两布局 + 折叠 + 多级展开 |
| B-02 | 菜单渲染与面包屑 | ✅ | `stores/menu.ts:flatMenus(visible/newWindow/icon/pinYin/initials)`、`components/MenuSearch.tsx:searchMenus`、`layouts/Layout.tsx:breadcrumb` | 权限过滤由 MenuTree 下发；新窗口、图标、高亮、面包屑齐全 |
| B-03 | 用户信息区 | ✅ | `layouts/Layout.tsx:user-menu(avatar/displayName/roleName)`、下拉含工作台/个人中心/安全中心/消息中心/设置中心/退出 | 角色名与系统管理入口按 `isSystemAdmin` |
| B-04 | 租户切换器 | ✅ | `layouts/Layout.tsx:tenants/switchTenant`、`api/index.ts:tenant 头` | 切换后刷新；含“管理后台”入口 |
| B-05 | 多标签 | ✅ | `layouts/Layout.tsx:createTab/openTab/closeTab/closeOtherTabs/closeAllTabs、TABS_KEY(sessionStorage)` | 首页不可关，支持刷新与关闭其它/全部 |
| B-06 | 菜单搜索/拼音 | ✅ | `stores/menu.ts:scoreMenu(pinYin/initials/path)`、`components/MenuSearch.tsx:Ctrl+K` | 名称/全拼/首字母，`~` 根菜单过滤 |
| B-07 | 主题/布局/语言 | ✅ | `components/ui/dropdown-menu` 主题与布局项、`index.css:.dark`、`lib/i18n.ts:setLanguage` + `Layout.tsx:reload` | 深/浅色、左右/上下、语言持久化 |
| B-08 | 403/404/加载页 | ✅ | `pages/status/StatusPages.tsx:ForbiddenPage/NotFoundPage/RateLimitedPage/ServerErrorPage/LoadingPage` | 401 由 `api/index.ts:onUnauthorized` 跳登录 |
| B-09 | 响应式基础 | ✅ | `layouts/Layout.tsx:shouldAutoCollapseSidebar/innerWidth、Tailwind sm/md/lg 断点`、`index.css:@media(960/1200)` | 窄屏自动折叠；表格容器横滚 |
| B-10 | 手机深度适配 | ✅ | `layouts/Layout.tsx:mobileOpen 抽屉遮罩/关闭、hidden sm:inline/lg:inline` | 抽屉菜单 + 触屏可达 |
| C-01 | 列表页框架 | ✅ | `pages/dynamic/DynamicPage.tsx:loadData/metaState(LodingPage/EmptyState/ErrorState)/分页/树表` | 查询区+工具栏+表格+分页；空/加载/错误 |
| C-02 | 搜索区控件 | ✅ | `components/list/SearchBar.tsx`、`lib/fieldControls.ts:resolveSearchControl/resolveControl` | 关键字/布尔/枚举/数据源/日期区间/LOV/地区 |
| C-03 | 表格列与 ItemType | ✅ | `pages/dynamic/DynamicPage.tsx:columns/单元格渲染`、`components/items/CellValue.tsx`、`lib/fieldControls.ts:formatStatValue` | 全 ItemType + 链接/虚拟列/彩色/行底色/列宽横滚 |
| C-04 | 列设置 | ✅ | `components/list/ColumnSetting.tsx`、`lib/columnPrefs.ts:buildColumnPrefs/save/load` | 显隐/顺序/固定/恢复默认/本地持久化 |
| C-05 | 工具栏与权限显隐 | ✅ | `pages/dynamic/DynamicPage.tsx:page.canImport/page.canExport/page.canDevelop`、`hasPermissionAction` | 按权限位与 `enableToolbar` 显隐 |
| C-06 | 导出多格式 | ✅ | `DynamicPage.tsx:EXPORT_FORMATS/导出处理`、`api/index.ts:getExportUrl` | Excel/Csv/Json/Xml/Zip，带查询条件 |
| C-07 | 导入多格式 | ✅ | `DynamicPage.tsx:importResult/normalizeImportReport/csvCell`、`lib/sanitize.ts` | 单入口识别 Excel/Csv/Json/Zip，展示成功/失败行 |
| C-08 | 删除选中/删除全部 | ✅ | `DynamicPage.tsx:usePage.getState().deleteAll(searchRef.current)/selected` | 无条件禁用；条件取当前查询参数 |
| C-09 | 清空/备份/恢复 | ✅ | `DynamicPage.tsx:page.canDevelop/开发操作菜单` | 仅开发模式 + 系统管理员，二次确认 |
| C-10 | 操作列与批量条 | ✅ | `DynamicPage.tsx:操作列/批量条/restore/双击编辑`、`components/ui/confirm-dialog.tsx` | 查看/编辑二选一、删除/恢复 + 批量启停删 + 自定义操作 |
| C-11 | 统计行 | ✅ | `DynamicPage.tsx:stat 行渲染`、`lib/fieldControls.ts:formatStatValue` | 主键列显示“总计”，按 ItemType 格式化 |
| C-12 | 图表 | ✅ | `DynamicPage.tsx:viewMode/chartInstances/normalizeChartList/echarts.resize/dispose` | 表格/图表切换，切回释放 |
| C-13 | 自定义 toolbar/渲染器/preset | ✅ | `DynamicPage.tsx:item.kind==='upload'/confirm/runToolbarItem`、`lib/renderers.ts` | 链接/请求/上传 + 渲染器注册 |
| D-01 | 表单与详情框架 | ✅ | `components/form/FormPanel.tsx`、`pages/dynamic/DynamicPage.tsx:formMode/openAdd/openEdit/detail` | addForm/editForm/detailForm 字段集、分组、响应式三列 |
| D-02 | 基础控件 | ✅ | `components/FieldInput.tsx`、`lib/fieldControls.ts:resolveControl/widgetOf` | 文本/大文本/布尔/数字/日期/下拉/多选/密码 |
| D-03 | 完整 ItemType | ✅ | `components/items/LovSelect.tsx/LovSelectTable.tsx/TreeSelect.tsx/RichTextEditor.tsx`、`lib/lov.ts` | LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标 |
| D-04 | 校验/fieldErrors/未保存确认 | ✅ | `FormPanel.tsx:localErrors/fieldErrors/dirty/beforeunload/dirtyConfirm`、`lib/fieldControls.ts:validateRequiredFields` | 必填 + 服务端字段错误 + 关闭前确认 |
| D-05 | 附件上传/预览/下载 | ✅ | `components/upload/AttachmentField.tsx`、`lib/sanitize.ts:validateUpload/isImageFile` | 上传类型/大小限制 + 预览/下载 |
| D-06 | 单对象配置页 | ✅ | `pages/dynamic/ConfigPage.tsx:load/save(PUT apiPrefix)`、`pages/admin/SettingsCenter.tsx` | 设置中心 5 单对象 + 4 列表型 |
| E-01 | 工作台渲染 | ✅ | `pages/home/Home.tsx:buildWorkbenchView/createWorkbenchLoader/appendMonitorPoint` | KPI/内容卡/监控曲线/快捷入口/系统信息 |
| E-02 | 卡片布局保存 | ✅ | `pages/home/Home.tsx:createWidgetLayoutLoader/mergeWidgetsWithLayout/moveWidget/saveLayoutChanges/resetLayoutChanges` | 拖动排序、隐藏恢复、保存/重置 |
| E-03 | AI 诊断 | ⛔ 已移除（禁止恢复） | —（原 `components/ai/AiDiagnoseDialog.tsx`、`lib/diagnose.ts`、`pages/home/Home.tsx` 入口已删除） | 独立 AI 诊断已废弃并移除，禁止恢复；系统健康诊断统一由 AI 助手「系统诊断」快捷指令承接（I-01） |
| F-01 | 通知铃铛 | ✅ | `components/notify/NotifyBell.tsx`、`lib/notify.ts:getNotifyCount/getRecentNotifications` | 未读数 + 最近消息 + 查看全部 |
| F-02 | 消息中心 | ✅ | `pages/notify/NotifyCenter.tsx:load/markRead/markAll/preferences/category/keyword`、`lib/notify.ts` | 分类/已读/时间/关键字 + 偏好 |
| F-03 | SSE 实时流 | ✅ | `lib/notify.ts:getStreamTicket/createNotifyStream/buildStreamUrl/nextReconnectDelay`、`lib/sse.ts` | 一次 ticket + 退避重连 + 轮询兜底 |
| F-04 | 设备注册/注销 | ✅ | `lib/notify.ts:registerNotifyDevice/unregisterNotifyDevice`、`NotifyCenter.tsx:deviceToken/platformOf` | 令牌 + 平台 |
| G-01 | 个人中心 | ✅ | `pages/profile/Profile.tsx`（头像/显示名/角色/在线/登录次数/上次 IP/注册时间） | `api.user.profile/updateProfile` |
| G-02 | 改密/绑定 | ✅ | `pages/profile/ProfileSecurity.tsx:verifyContact/changePassword/binds/unbind` | 邮箱/手机验证与换绑、第三方绑定 |
| G-03 | MFA 管理/关闭账号 | ✅ | `ProfileSecurity.tsx:mfaSetup/mfaActivate/mfaDisable/closeAccount` | 二维码/密钥/备用码 |
| H-01 | 通用实体页 | ✅ | `pages/dynamic/DynamicPage.tsx`（`/meta` 驱动，树表/只读/详情） | 同一页面承载列表/表单/详情 |
| H-02 | 角色权限树 | ✅ | `pages/admin/RolePermission.tsx:/Admin/Role/PermissionTree、SavePermission` | 菜单树 × 权限位矩阵 |
| H-03 | 用户角色分配 | ✅ | `pages/admin/UserRoles.tsx:api.page.update('/Admin/User',{roleId,roleIds})` | 主角色 + 角色组 |
| H-04 | 设置中心 | ✅ | `pages/admin/SettingsCenter.tsx:SINGLE_PAGES/LIST_PAGES + ConfigPage` | 5 单对象 + 4 列表型 |
| H-05 | 文件管理 | ✅ | `pages/admin/FileManager.tsx:Upload/Download/Delete/Mkdir/Rename/Compress/Decompress/Copy/Paste/Move` | 全量文件操作 + 二次确认 |
| H-06 | 数据库/值集/作业/部件/通知 | ✅ | `pages/admin/OpsTools.tsx`（6 Tab：Db/Lov/CronJob/Widget/NotificationSend） | 全部对接现有 API |
| H-07 | 无 meta 降级 | ✅ | `pages/status/StatusPages.tsx:UnsupportedPage(noMeta/interfaceOnly/loadFailed)`、`DynamicPage.tsx:metaState` | 不白屏、不 404，可重试 |
| I-01 | AI 助手 | ✅ | `components/ai/AiAssistant.tsx`、`lib/aiContext.ts/aiFill.ts/markdown.ts/mermaid.ts` | SSE 对话、页面上下文、表单桥接、Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `lib/i18n.ts:translate/useT(872 处 t() 调用)/translations.extra.ts`、`lib/i18n.ts:setLanguage` + `Layout.tsx:reload` | 静态文案全走词表；菜单/字段由 Accept-Language 下发；`html lang` 同步 |
| J-02 | 状态/反馈/确认/权限显隐 | ✅ | `EmptyState/ErrorState/onRetry`、`lib/toast.ts:toast`、`components/ui/confirm-dialog.tsx`、`hasPermissionAction` | 加载/空/错误/重试 + 反馈 + 危险确认 + 权限显隐 |
| J-03 | 401/403/429/令牌/SSE ticket | ✅ | `api/index.ts:onUnauthorized/onResponseError(403/429)`、`lib/notify.ts:getStreamTicket` | 令牌仅 Authorization；SSE 一次性 ticket |
| J-04 | XSS 与上传限制 | ✅ | `lib/sanitize.ts:sanitizeHtml/sanitizeRichTextHtml/escapeHtml/validateUpload`、`lib/markdown.ts` | HTML/Markdown 净化 + 上传类型/大小提示 |
| J-05 | 设计先行与 token | ✅ | `index.css::root/.dark(oklch tokens)/@theme inline/--radius`、`components/ui/*` 设计系统 | 统一配色/圆角/间距；三列表单栅格 960/1200 |

## 统计

| 判定 | 数量 |
|---|---:|
| ✅ | 59 |
| ⛔ 已移除（E-03，禁止恢复） | 1 |
| N/A | 0 |
| ❌/⚠️ 未修复 | 0 |

（完）
