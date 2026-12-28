# Soybean 皮肤 · 《皮肤功能清单》60 条逐条取证

> 日期：2026-12-04
> 仓库：`C:\X\NewLife.Cube.Soybean`（`NewLife.Cube.Soybean/web`）
> 方法：逐条对照 `Doc/UI设计/皮肤功能清单.md` §3 与 §5.5；证据只取皮肤 `web/src` 内的真实实现，不以共享包代证。
> 本轮修复：J-01（登录页品牌/卖点文案与用户详情标签并入 `page.login.*`/既有词条，zh/en 双语 + 类型声明）。
> 2026-12-28：E-03 独立 AI 诊断入口已废弃并移除（工作台按钮、`diagnoseVisible`/`startDiagnose`/`openDiagnose`、诊断弹窗、专用 SSE 与专用词条已删除），禁止恢复；系统健康诊断统一由 AI 助手内的「系统诊断」快捷指令（`page.ai.diagnose`）承接。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|---|---|---|---|---|
| A-01 | 登录页与能力开关 | ✅ | `views/_builtin/login/index.vue:toLoginConfig/cubeApi.user.getLoginConfig`、`modules/pwd-login.vue:needCaptcha/refreshCaptcha`、`modules/code-login.vue` | 密码/验证码页签由 `login.*` 控制 |
| A-02 | 注册页 | ✅ | `views/_builtin/login/modules/register.vue:sendCode/register` | 用户名/手机/邮箱注册 + 激活提示 |
| A-03 | 找回密码 | ✅ | `views/_builtin/login/modules/reset-pwd.vue:sendCode/resetPassword` | 按渠道两步重置 |
| A-04 | 账号激活 | ✅ | `views/_builtin/auth/activate.vue:activateByLink/activateByCode/sendActivateCode` | 链接 + 验证码 |
| A-05 | MFA 登录 | ✅ | `modules/pwd-login.vue:extractMfaToken/mfaVerify/mfaCode` | `mfa_required:` 分流二次验证 |
| A-06 | OAuth 回跳注册 | ✅ | `router/guard/route.ts:oauthToken→/login/register`、`register.vue:getOAuthPendingInfo/oauthToken` | 预填 + `category:'oauth'` |
| A-07 | SSO/OIDC | ✅ | `modules/pwd-login.vue:handleOAuth(/Sso/Login/{name})`、`register.vue` 回跳 | 已绑定直接登录 |
| A-08 | 退出登录 | ✅ | `layouts/modules/global-header/components/user-avatar.vue:logout`、`store/modules/auth/index.ts:resetStore` | 二次确认后回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/base-layout/index.vue:themeStore.layout.mode(vertical/horizontal/vertical-mix/horizontal-mix)/siderCollapse`、`global-menu/*` | 五种布局 + 折叠 + 多级 |
| B-02 | 菜单渲染与面包屑 | ✅ | `store/modules/route/index.ts`（菜单树/扁平化）、`global-menu/components/menu-item.vue`、`global-breadcrumb/index.vue` | visible/newWindow/图标/高亮/面包屑 |
| B-03 | 用户信息区 | ✅ | `global-header/components/user-avatar.vue:workbench/profile/security/logout`、用户名/角色展示 | 含租户切换 |
| B-04 | 租户切换器 | ✅ | `global-header/components/tenant-switcher.vue`、`store/modules/auth/index.ts:switchTenant` | 切换后刷新菜单与数据 |
| B-05 | 多标签 | ✅ | `store/modules/tab/index.ts:addTab/closeTab/closeOthers/closeAll`、`global-tab/index.vue`、`context-menu.vue` | 首页固定，sessionStorage 持久化 |
| B-06 | 菜单搜索/拼音 | ✅ | `shared/menu-search.ts:searchMenus`、`global-search/components/search-modal.vue` | 名称/拼音/首字母，`~` 过滤 |
| B-07 | 主题/布局/语言 | ✅ | `store/modules/theme/index.ts:setThemeMode/setLayoutMode/setThemeColor`、`global-header/components/theme-button.vue`、`common/lang-switch.vue` | 主题/布局/语言持久化 |
| B-08 | 403/404/加载页 | ✅ | `components/common/exception-base.vue:403/404/500`、`router/guard/route.ts`、`routes.ts:exception` | 401 由 `api/cube.ts:onUnauthorized` |
| B-09 | 响应式基础 | ✅ | `store/modules/app/index.ts:isMobile/breakpoints/backupThemeSettingBeforeIsMobile`、`base-layout` 栅格 | 移动自动折叠 + 桌面流式 |
| B-10 | 手机深度适配 | ✅ | `appStore.isMobile` 驱动 `base-layout/is-mobile` 与抽屉侧栏 | 触屏可达 |
| C-01 | 列表页框架 | ✅ | `views/dynamic/components/entity-list.vue:usePage/metaError/loading/errorMessage`、`views/dynamic/index.vue` | 查询区+工具栏+表格+分页 |
| C-02 | 搜索区控件 | ✅ | `views/dynamic/components/search-bar.vue`、`shared/query.ts:buildSearchParams` | 关键字/布尔/枚举/数据源/日期/数值/LOV/地区 |
| C-03 | 表格列与 ItemType | ✅ | `entity-list.vue:columns/cell render/stat`、`shared/cell-style.ts`、`shared/number-format.ts` | 全 ItemType + 链接/虚拟列/彩色/行底色/列宽横滚 |
| C-04 | 列设置 | ✅ | `components/advanced/table-column-setting.vue`、`shared/column-prefs.ts` | 显隐/顺序/固定/持久化 |
| C-05 | 工具栏与权限显隐 | ✅ | `entity-list.vue:canExport/canImport/showDevelop/showToolbar` | 权限位 + `enableToolbar` |
| C-06 | 导出多格式 | ✅ | `entity-list.vue:导出菜单/EXPORT_FORMATS`、`hooks/common/table.ts` | Excel/Csv/Json/Xml/Zip |
| C-07 | 导入多格式 | ✅ | `entity-list.vue:import 流程/importResult`、`shared` 导入报告 | 单入口识别 + 成功/失败行 |
| C-08 | 删除选中/删除全部 | ✅ | `entity-list.vue:handleDeleteAll/canClearTable/page.deleteAll(currentConditions)` | 有条件才可删全部 |
| C-09 | 清空/备份/恢复 | ✅ | `entity-list.vue:showDevelop/develop 菜单/canClearTable` | 开发模式 + 系统管理员 + 确认 |
| C-10 | 操作列与批量条 | ✅ | `entity-list.vue:rowPrimaryAction/批量条/deleteSelect/handleDeleteAll/恢复/双击编辑` | 行主操作查看/编辑二选一；自定义批量与行操作 |
| C-11 | 统计行 | ✅ | `entity-list.vue:statData/pageStat/stat 渲染`、`shared/number-format.ts` | 主键列“总计” |
| C-12 | 图表 | ✅ | `entity-list.vue:openChart/chartList`、`views/dynamic/components/entity-chart-dialog.vue` | 表格/图表弹窗 |
| C-13 | 自定义 toolbar/渲染器/preset | ✅ | `entity-list.vue:toolbar/handleToolbar/handleToolbarUpload/getToolbarRenderer`、`shared/renderers.ts`、`shared/form-preset.ts` | 链接/请求/上传 + 渲染器 + preset |
| D-01 | 表单与详情框架 | ✅ | `views/dynamic/components/entity-form-dialog.vue:formRef/rules/emit('submit')`、`views/user/detail.vue` | 分组/三列栅格/只读详情 |
| D-02 | 基础控件 | ✅ | `entity-form-dialog.vue` + `views/dynamic/components/*`（input/number/select/date/switch）、`shared/field-lookup.ts` | 文本/大文本/布尔/数字/日期/下拉/多选/密码 |
| D-03 | 完整 ItemType | ✅ | `components/area-select.vue/time-span-input.vue/file-uploader.vue/rich-editor.vue/icon-picker.vue`、`shared/field-groups.ts` | LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标 |
| D-04 | 校验/fieldErrors/未保存确认 | ✅ | `entity-form-dialog.vue:rules/applyFieldErrors/validateJson/requestClose` | 必填 + 服务端 fieldErrors + 关闭确认 |
| D-05 | 附件上传/预览/下载 | ✅ | `file-uploader.vue`、`entity-form-dialog.vue` 文件字段回填 | 类型/大小限制 |
| D-06 | 单对象配置页 | ✅ | `views/dynamic/settings/settings-page.vue:entryTitle/handleTabChange`、`settings-form.vue:apiPrefix/resolveWidgets/save` | 5 单对象 + 4 列表型 |
| E-01 | 工作台渲染 | ✅ | `views/workbench/index.vue:buildWorkbenchView/appendMonitorPoint`、`kpi-card.vue/monitor-chart.vue` | KPI/内容卡/曲线/快捷入口 |
| E-02 | 卡片布局保存 | ✅ | `views/workbench/index.vue:createWidgetLayoutLoader/mergeWidgetsWithLayout/moveWidget/saveLayoutChanges/resetLayoutChanges` | 拖动/隐藏/保存/重置 |
| E-03 | AI 诊断入口（管理员 SSE 报告） | 🚫 已废弃（已移除，禁止恢复） | 原 `views/workbench/index.vue` 的 `diagnoseVisible`、`startDiagnose`、`openDiagnose`、诊断弹窗与 `/api/Admin/Index/AiDiagnose` SSE 已删除；`layouts/modules/ai-assistant/index.vue:quickPrompts` 保留「系统诊断」快捷指令，经 `/Ai/AiChat` 承接 | 独立入口禁止恢复；单测 `tests/workbench-ai-diagnosis.test.ts` 防回归 |
| F-01 | 通知铃铛 | ✅ | `global-header/components/notification-bell.vue:notifyStore/unread/recent` | 未读数 + 最近消息 |
| F-02 | 消息中心 | ✅ | `views/notify/index.vue:markRead/markAllRead/selectCategory/keyword/preferences` | 分类/已读/时间/关键字 |
| F-03 | SSE 实时流 | ✅ | `shared/notify.ts:createNotifyStream/parseSseBlock`、`store/modules/notify/index.ts:startStream/issueTicket` | ticket + 退避重连 + 轮询兜底 |
| F-04 | 设备注册/注销 | ✅ | `views/notify/index.vue:registerDevice/unregisterDevice/deviceToken` | 令牌 + 平台 |
| G-01 | 个人中心 | ✅ | `views/profile/index.vue:profile/logins/lastLogin/lastLoginIP/registerTime/online` | 头像/显示名/角色 |
| G-02 | 改密/绑定 | ✅ | `views/profile/security.vue:verifyContact/changePassword`、`views/profile/index.vue:binds/unbindProvider` | 邮箱/手机换绑、第三方绑定 |
| G-03 | MFA 管理/关闭账号 | ✅ | `views/profile/security.vue:loadMfaStatus/setupMfa/verifyContact/closeAccount` | 二维码/备用码 |
| H-01 | 通用实体页 | ✅ | `views/dynamic/index.vue` + `entity-list.vue` + `entity-form-dialog.vue`（`/meta` 驱动） | 列表/表单/树表/只读 |
| H-02 | 角色权限树 | ✅ | `views/dynamic/components/role-permission-picker.vue`、`shared/role-permission.ts` | 菜单树 × 权限位保存 |
| H-03 | 用户角色分配 | ✅ | `role-permission-picker.vue`（主角色 + 角色组） | 用户表单内分配 |
| H-04 | 设置中心 | ✅ | `views/dynamic/settings/settings-page.vue:entries` + `settings-form.vue` | 5 单对象 + 4 列表型 |
| H-05 | 文件管理 | ✅ | `views/file/index.vue:uploadFile/download/compress/decompress/paste(move)/rename/Mkdir` | 浏览/上传/下载/压缩/解压/复制/移动 |
| H-06 | 数据库/值集/作业/部件/通知 | ✅ | `views/dynamic/pages/db-page.vue:loadDatabases/openSchema/openDiff/compact/backup`、`lov-page.vue:openAdd/openEdit/save/remove`、`widget-page.vue`、`views/notification-send/index.vue` | 六类特殊页均有实现 |
| H-07 | 无 meta 降级 | ✅ | `entity-list.vue:metaError/metaUnavailable`、`components/common/exception-base.vue`、`router/guard/route.ts` | 不白屏、不 404 |
| I-01 | AI 助手 | ✅ | `layouts/modules/ai-assistant/index.vue:AiChat/OperationResult/diagnose`、`shared/ai-markdown.ts/ai-context.ts/ai-fill.ts` | SSE 对话、上下文、表单桥接、Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `locales/index.ts:setupI18n/setLocale/$t`、`locales/langs/zh-cn.ts/en-us.ts`、`shared/site-language.ts:applyLanguageToDocument` | **本轮补齐**登录品牌/卖点与详情标签；菜单/字段由 Accept-Language 下发；RTL |
| J-02 | 状态/反馈/确认/权限显隐 | ✅ | `exception-base.vue`、`window.$message`、`ElMessageBox.confirm`、`canExport/canImport/showDevelop` | 加载/空/错误/重试 + 危险确认 |
| J-03 | 401/403/429/令牌/SSE ticket | ✅ | `api/cube.ts:onUnauthorized/onResponseError(403/429)/onFieldError`、`store/modules/notify/index.ts:StreamTicket` | 令牌仅 Authorization |
| J-04 | XSS 与上传限制 | ✅ | `shared/ai-markdown.ts`（净化）、`views/file/index.vue` 上传类型/大小校验、`shared/notify` | HTML/Markdown 过滤 + 上传限制 |
| J-05 | 设计先行与 token | ✅ | `theme/settings.ts:tokens/colors`、`theme/vars.ts:themeVars`、`styles/scss/element-plus.scss`、`store/modules/theme/shared.ts` | 主题色/圆角/间距 token 统一 |

## 统计

| 判定 | 数量 |
|---|---:|
| ✅ | 59 |
| 🚫 已废弃（已移除，禁止恢复） | 1 |
| N/A | 0 |
| ❌/⚠️ 未修复 | 0 |

（完）
