# Vue 皮肤逐条取证（60/60）

> 日期：2026-12-04｜仓库：本仓库 `NewLife.Cube.Vue/web`
> 证据路径相对 `NewLife.Cube.Vue/web`；`core/` 为共享皮肤内核，`apps/cube-admin/` 为管理端应用。
> 判定口径：入口可见 + 真实调用共享包/API + 权限受控 + 成功/失败反馈 + 异常降级。运行时证据见 `e2e/`（102 条 E2E 全通过）。

| 编号 | 能力 | 文件:关键符号 |
|------|------|----------------|
| A-01 | 登录页与能力开关 | `core/pages/LoginPage.vue`: `loginMode` / `sendLoginCode` / `captcha` / `handleLogin`；`core/pages/LoginForm.vue` |
| A-02 | 注册页 | `core/pages/RegisterForm.vue`: `handleSubmit` / `sendMailCode` / `sendMobileCode`；`core/pages/LoginPage.vue`: `handleRegister` |
| A-03 | 找回密码 | `core/pages/ForgotPasswordPage.vue`；`core/utils/forgotPassword.ts` |
| A-04 | 账号激活 | `core/pages/ActivatePage.vue`；`core/utils/loginApi.ts`: `activateByLink` / `activateByCode` / `sendActivateCode` |
| A-05 | MFA 登录 | `core/pages/LoginPage.vue`: `mfaToken` / `handleMfaVerify`；`core/utils/loginApi.ts`: `mfaVerify` |
| A-06 | OAuth 回跳注册 | `core/pages/LoginPage.vue`: `oauthToken` / `oauthPending`；`core/pages/RegisterForm.vue`: `oauthToken` prop；`core/routes/index.ts`: `/register` |
| A-07 | SSO/OIDC | `core/pages/LoginPage.vue`: `buildOAuthUrl` / `handleOAuth`；`core/pages/ProfileSecurity.vue`: `getBinds` / `unbindApi`；`e2e/sso.spec.ts`（3 条） |
| A-08 | 退出登录 | `core/components/UserProfile.vue`: `handleLogout`；`core/stores/user.ts`: `logout` |
| B-01 | 布局/多级菜单/折叠 | `core/layouts/MainLayout/index.vue`、`CyberLayout/index.vue`、`TopMenu/index.vue` |
| B-02 | 菜单渲染与面包屑 | `core/stores/menu.ts`；`core/utils/menuRoutes.ts`；`core/layouts/MainLayout/Breadcrumb/index.vue` |
| B-03 | 用户信息区 | `core/components/UserProfile.vue`；`core/stores/user.ts` |
| B-04 | 租户切换器 | `core/components/UserProfile.vue`: `showTenantSwitch` / `handleSwitchTenant` |
| B-05 | 多标签 | `core/layouts/VueLayout/VueTabs.vue`、`core/components/TabContextMenu.vue`（目标标签右键菜单：刷新当前/关闭当前/关闭其他/关闭全部，固定标签保护）；`core/stores/tabs.ts`；`core/utils/menuTab.ts` |
| B-06 | 菜单搜索/拼音 | `core/utils/menuSearch.ts`；`core/layouts/MainLayout/Navbar/Menu/index.vue` |
| B-07 | 主题/布局/语言 | `core/components/ThemeSwitcher.vue`、`LayoutSwitcher.vue`、`LanguageSwitch.vue` |
| B-08 | 403/404/加载页 | `core/pages/PageUnauthorized.vue`、`PageNotFound.vue`、`Loading.vue` |
| B-09 | 响应式基础 | `core/layouts/MainLayout/index.vue` 媒体查询；`core/components/CubeTable/CubeTable.vue` |
| B-10 | 手机深度适配 | `core/layouts/MainLayout/index.vue`: `isMobile` / `mobileOpen`；`MainLayout/Navbar/index.vue`: `navbar-menu-btn` |
| C-01 | 列表页框架 | `core/pages/AutoPage.vue`；`core/views/index.vue`；`core/components/CubeTable/CubeTable.vue` |
| C-02 | 搜索区控件 | `core/views/components/ListSearchBar.vue`；共享 `resolveSearchControl` |
| C-03 | 表格列与 ItemType | `core/views/components/ListTableContent.vue`: `resolveListControl` / `getCellHtml` |
| C-04 | 列设置 | `core/components/CubeTable/CubeTableColumnSetting.vue` |
| C-05 | 工具栏与权限显隐 | `core/views/components/ListToolbar.vue`；`core/utils/permission.ts` |
| C-06 | 导出多格式 | `core/components/CubeTable/CubeTableActions.vue`；共享 `getExportUrl` |
| C-07 | 导入多格式 | `core/components/CubeTable/CubeTableActions.vue`: `importFile`；`core/views/modals/list-form-dialog` |
| C-08 | 删除选中/删除全部 | `core/components/CubeTable/CubeTableBatchBar.vue`；`core/views/modals/list-form-dialog/ListFormDialog.vue` |
| C-09 | 清空/备份/恢复 | `core/components/CubeTable/CubeTableActions.vue`: `Develop` 动作；`core/views/modals/list-form-dialog` |
| C-10 | 操作列与批量条 | `core/components/CubeTable/CubeTableActions.vue`（工具栏/批量）；`CubeTableGrid.vue`（行主操作查看/编辑二选一，双击同口径）；`CubeTableBatchBar.vue` |
| C-11 | 统计行 | `core/components/CubeTable/CubeTable.vue`: `stat`；`core/views/components/ListPageFooter.vue` |
| C-12 | 图表 | `core/views/components/ListChartDialog.vue`、`ListChartButton.vue`；共享 `normalizeChartList` |
| C-13 | 自定义 toolbar/渲染器/preset | `core/engine/pagePreset.ts`；`core/composables/useSections.ts`；`core/utils/pageSections.ts` |
| D-01 | 表单与详情框架 | `core/views/form.vue`、`object.vue`；`core/views/modals/list-form-dialog/ListFormDialog.vue` |
| D-02 | 基础控件 | `core/views/components/FormContent.vue`；共享 `resolveControl` |
| D-03 | 完整 ItemType | `core/views/components/FormContent.vue`；`core/components/AreaSelect`、`LovSelect`、`TimeSpanInput`、`Uploader.vue` |
| D-04 | 校验/fieldErrors/未保存确认 | `core/views/components/FormContent.vue`；`core/views/modals/list-form-dialog/openListFormDialog.ts`；共享 `validateRequiredFields` |
| D-05 | 附件上传/预览/下载 | `core/components/Uploader.vue`；共享 `uploadFile` |
| D-06 | 单对象配置页 | `core/views/object.vue`；`apps/cube-admin/src/views/admin/settings/SettingsForm.vue` |
| E-01 | 工作台渲染 | `core/pages/PageHome.vue`；`core/pages/workbench/*` |
| E-02 | 卡片布局保存 | `core/pages/workbench/layout.ts`；`core/utils/...` 布局加载器 |
| E-03 | AI 诊断（已废弃，禁止恢复） | 不提供独立入口；系统诊断由 I-01 `core/components/ai/AiAssistant.vue` 的「系统诊断」快捷指令承接 |
| F-01 | 通知铃铛 | `core/components/NotificationBell.vue`；`core/stores/notification.ts` |
| F-02 | 消息中心 | `core/pages/NotificationPage.vue`；`core/stores/notification.ts` |
| F-03 | SSE 实时流 | `core/stores/notification.ts`: `StreamTicket` / `connect` / `startPolling` |
| F-04 | 设备注册/注销 | `core/pages/NotificationPage.vue`: `registerDevice` / `unregisterDevice` |
| G-01 | 个人中心 | `core/pages/PageProfile.vue`；共享 `api.user.profile` |
| G-02 | 改密/绑定 | `core/pages/ProfileSecurity.vue`: `handleChangePassword` / `loadBinds` / `handleUnbind` |
| G-03 | MFA 管理/关闭账号 | `core/pages/ProfileSecurity.vue`: `loadMfa` / `startMfaSetup` / `confirmMfaSetup` / `handleCloseAccount` |
| H-01 | 通用实体页 | `core/pages/DefaultEntity.vue`；`core/pages/AutoPage.vue` |
| H-02 | 角色权限树 | `apps/cube-admin/src/views/admin/role/components/RolePermissionDialog.vue` |
| H-03 | 用户角色分配 | `apps/cube-admin/src/views/admin/user/components/UserRoleDialog.vue` |
| H-04 | 设置中心 | `apps/cube-admin/src/views/admin/settings/SettingsPage.vue`、`SettingsTabs.vue`、`useSettingsPage.ts` |
| H-05 | 文件管理 | `apps/cube-admin/src/views/admin/file/index.vue`: `handleMkdir` / `handleRename` / `handleCopy` / `handlePaste` |
| H-06 | 数据库/值集/作业/部件/通知 | `apps/cube-admin/src/views/admin/db`、`lov`；`/Cube/CronJob`、`/Cube/Widget` 动态页；`admin/notification-send/index.vue` |
| H-07 | 无 meta 降级 | `core/pages/DefaultEntity.vue`: `probeEntityPage` → AutoPage / PageNotFound |
| I-01 | AI 助手 | `core/components/ai/AiAssistant.vue`: `renderMarkdown` / 工具桥接 |
| J-01 | 全页面多语言 | `core/i18n/locales/*`（11 语，共享包 `@newlifex/cube/i18n`）；`core/components/LanguageSwitch.vue` |
| J-02 | 状态/反馈/确认/权限显隐 | `core/utils/request.ts` 错误钩子；`core/components/Notification.ts`；`core/utils/permission.ts` |
| J-03 | 401/403/429/令牌/SSE ticket | `core/utils/request.ts`: `handleUnauthorized` / 429 分支；`core/utils/token.ts`；`core/stores/notification.ts` |
| J-04 | XSS 与上传限制 | `core/utils/sanitize.ts`；`core/views/components/ListTableContent.vue`；`core/components/Uploader.vue`: `MAX_UPLOAD_SIZE` |
| J-05 | 设计先行与 token | `core/themes/*`；`scripts/check-theme-tokens.mjs`；`Doc/UI设计/设计稿/Vue` |

## 运行时证据

| 项 | 结果 |
|----|------|
| `pnpm --filter ./NewLife.Cube.Vue/web run type-check` | 0 错误 |
| `pnpm --filter ./NewLife.Cube.Vue/web build` | 成功 |
| `pnpm --filter ./NewLife.Cube.Vue/web run test:unit` | 73 文件 / 920 用例通过 |
| `pnpm exec playwright test` | 102 通过 / 0 失败 / 0 跳过 |
| SSO 专项 | `e2e/sso.spec.ts` 3 条通过（入口跳转、`#token` 回跳、未绑定注册） |
