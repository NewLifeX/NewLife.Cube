# React 皮肤 ·《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 仓库：`C:\X\NewLife.Cube.React`（web=`NewLife.Cube.React/web`）
> 基准：`C:\X\NewLife.Cube\Doc\UI设计\皮肤功能清单.md` v2.1（§3 全部条目 + §5.5 不适用）
> 判定：✅ 有真实实现且覆盖该条全部子能力；N/A 属 §5.5 不适用；⚠️ 缺子能力/空壳（本次已修复的另行标注）；已废弃并移除（禁止恢复）
> 证据口径：路径相对 `web/src`；"共享包"仅作数据来源说明，皮肤侧接线与 UI 必须能指到文件。

**结论：✅ 59 条 / 已废弃并移除 1 条（E-03，禁止恢复）/ N/A 0 条 / 修复 1 条（J-04 详情 HTML 净化）。**

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|------|------|:----:|------------------------|------|
| A-01 | 登录能力开关 | ✅ | `pages/Login/index.tsx`：`useLoginConfig`、`showPassword/showSms/showMail/showCaptcha`、`captchaProviders`、限流倒计时；`hooks/useLoginConfig.ts`：`getLoginConfig/getCaptcha` | 品牌取 `/Cube/Site`；密码走 Challenge 加密；`?tenant=` 透传 |
| A-02 | 注册页 | ✅ | `pages/Register/index.tsx`；`pages/Login/RegisterPanel.tsx`：`registerByPassword/registerByPhone/registerByEmail/registerByOAuth`、`pendingActivation` + "去激活" | 按 `register.*` 控制用户名/手机/邮箱/OAuth；注册后待激活提示 |
| A-03 | 找回密码 | ✅ | `pages/ForgotPassword/index.tsx`：`guessChannel`、`sendCode`、`resetPassword` 两步；`utils/accountChannel.ts` | 按账号格式自动选短信/邮件，可手动切换 |
| A-04 | 账号激活 | ✅ | `pages/Activate/index.tsx`：`activateByLink`、`activateByCode`、`sendActivateCode`、重发倒计时 | 链接激活 + 验证码激活 + 重发 |
| A-05 | MFA 登录 | ✅ | `pages/Login/index.tsx`：`MfaLoginLogic`、`extractMfaToken`、`mfaVerify`；`pages/Login/__tests__/LoginMfa.test.tsx` | 登录返回 `mfa_required:` 进入二步验证 |
| A-06 | OAuth 回跳注册 | ✅ | `pages/Login/RegisterPanel.tsx`：`loadOAuthPendingInfo`、`category=oauth`、`oauthToken` 预填/绑定 | 预填用户名/邮箱/手机并按渠道提交 |
| A-07 | SSO/OIDC 与绑定 | ✅ | `pages/Login/index.tsx`：`/Sso/Login/{name}?source=front-end`；`pages/ProfileSecurity/index.tsx`：`binds/unbind` | 已绑定直接登录；未绑定由后端引导注册；安全中心解绑 |
| A-08 | 退出登录 | ✅ | `stores/user.ts`：`logoutAndRedirect`；`components/UserMenu.tsx`：退出登录项 | 清令牌并回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/MainLayout/index.tsx`：`side/top/mix`、`Sider collapsible`、`Drawer`；`stores/layout.ts`；`components/SiderMenu.tsx`：antd `Menu` 递归 items | 三种布局持久化；移动端 Sider→Drawer |
| B-02 | 菜单渲染 | ✅ | `stores/menu.ts`；`utils/menuNav.ts`：`buildMenuItemsFromFlat/resolveMenuSelection`；`utils/menuItems.tsx`：`isExternalMenuUrl`；`layouts/MainLayout/HeaderBar.tsx`：`Breadcrumb` | 权限/visible 由后端菜单树过滤；`newWindow`/外链新窗口；当前高亮 + 面包屑 |
| B-03 | 用户信息区 | ✅ | `components/UserMenu.tsx`：`Avatar`、`displayName`、`roleName`、工作台/个人中心/安全中心/退出登录 | 头像 + 昵称 + 角色 + 三个入口 + 退出 |
| B-04 | 租户切换器 | ✅ | `components/UserMenu.tsx`：`showTenant`、`switchTenant`；`stores/user.ts` | 当前租户 + 可切换列表 + 系统管理后台；切换后刷新 |
| B-05 | 多标签 | ✅ | `components/TabsView.tsx`：右键菜单 `/刷新当前/关闭当前/关闭其他/关闭全部`；`stores/tabs.ts`：`sessionStorage`、`refreshTab` | 首页固定不可关；会话恢复 |
| B-06 | 菜单搜索 | ✅ | `components/NavbarSearch.tsx`；`utils/menuSearch.ts`：`pinYin/initials/score` | 名称/拼音/首字母；`~` 根菜单仅进快捷入口 |
| B-07 | 主题/布局/语言 | ✅ | `stores/theme.ts`、`stores/layout.ts`（localStorage）；`components/LanguageSwitch.tsx`；`i18n/index.ts`：`applyLanguageAttributes`、`Accept-Language` | 明暗/布局持久化；语言切换同步 `html lang/dir` 与后端元数据 |
| B-08 | 403/404/加载页 | ✅ | `pages/Unauthorized/index.tsx`、`pages/NotFound/index.tsx`、`pages/Loading/index.tsx`、`pages/ServerError/index.tsx`；`layouts/RootLayout.tsx` 鉴权重定向 | 401→登录、403/404 状态页、路由切换 Loading |
| B-09 | 响应式基础 | ✅ | `styles/global.css`：`.cube-shell-page-container{width:min(1440px,100%)}`、`@media 992/768/640`；`styles/entity.css`：`@media 992/720` | 2K/4K 内容限宽 1440 居中；平板栅格；手机不破版 |
| B-10 | 手机深度适配 | ✅ | `layouts/MainLayout/index.tsx`：`matchMedia('(max-width: 991.98px)')` + `Drawer`；`styles/global.css`：`@media (hover:none) and (pointer:coarse)`、批量条 sticky | 抽屉菜单、触屏点按尺寸、窄屏批量条 |
| C-01 | 列表页框架 | ✅ | `views/list/EntityListPage.tsx`；`views/list/components/TableContent.tsx`（`Empty/Spin`）、`ListPagination.tsx`、`views/list/utils/treeData.ts`：`detectTreeField` | 查询区+工具栏+表格+分页；空/加载/错误(Result+重试)；树表；`isReadOnly` 只读 |
| C-02 | 搜索区 | ✅ | `views/list/components/SearchBar.tsx`：`resolveSearchControl/resolveAreaMaxLevel`、`canCollapse`、重置 | 模糊/布尔/枚举/多选/数据源/日期区间/数值区间/地区/LOV；条件多可折叠 |
| C-03 | 表格列 | ✅ | `views/list/components/TableContent.tsx`：`resolveListControl/resolveColumnWidth/resolveColumnAlign`、`url/virtual/dataAction`、`cellClass/rowClass` | 全 ItemType + 超链接/虚拟列/颜色/行底色/列宽对齐/横滚 |
| C-04 | 列设置 | ✅ | `views/list/components/ColumnSetting.tsx`；`views/list/utils/columnPrefs.ts`：`loadColumnPrefs/fixedColumnMap` | 显隐/顺序/固定列/恢复默认/localStorage 持久化 |
| C-05 | 工具栏 | ✅ | `views/list/components/Toolbar.tsx`：`canAdd/canImport/canExport/canDevelop/canChart`、`EXPORT_FORMATS`、高级菜单分组 | 添加/导入/导出/刷新/图表/高级；按权限显隐 |
| C-06 | 导出 | ✅ | `views/list/EntityListPage.tsx`：`handleExport` → `GET {type}/export`（`responseType:'blob'`）+ `downloadBlob/blobExt/dateStamp` | Excel/Csv/Json/Xml/Zip；中文/英文表头由后端；失败提示 |
| C-07 | 导入 | ✅ | `views/list/EntityListPage.tsx`：`handleImport/importFile`、`importErrorsToCsv`；`utils/importResult.ts` | 单入口 `.xls/.xlsx/.csv/.json/.zip`；成功/失败行 + 失败行 CSV |
| C-08 | 删除选中/全部 | ✅ | `EntityListPage.deleteSelect/deleteAll`；`Toolbar`：无条件时禁用"删除全部" | 条件取当前查询参数；二次确认 |
| C-09 | 清空/备份/恢复 | ✅ | `EntityListPage.handleBackup/handleRestore/handleBackupExport/handleClear`：`${type}/Develop?act=...`；`modal.confirm` | 仅 `canDevelop`（开发模式+系统管理员）显示；二次确认 |
| C-10 | 操作列与批量条 | ✅ | `views/list/components/BatchBar.tsx`；`TableContent`：查看/编辑二选一、删除/恢复、`onDoubleClick`；`Toolbar.buildMetaToolbarPayload`（`include: keys`） | 查看/编辑二选一、删除/恢复；批量启用/停用/删除；自定义 toolbar/行操作；双击同口径 |
| C-11 | 统计行 | ✅ | `views/list/components/TableContent.tsx`：`statData` 合计行 + `resolveListControl` 格式化；`views/form/detailValue.tsx` | 与列同格式；主键列显示"总计" |
| C-12 | 图表 | ✅ | `views/list/components/ChartView.tsx`：`echarts` 渲染/`resize`/销毁；`EntityListPage.canChart`、`toggleListView` | 表格/图表切换；无图表数据不显示切换；切回释放实例 |
| C-13 | 自定义 | ✅ | `rendering/pageExtensions.ts`：`registerPagePreset/getPageExtension`；`views/list/components/toolbarRenderers.ts`；`views/list/EntityListPage.tsx`：`pagePreset` | toolbar link/action/upload、字段渲染器、preset、M3 自定义页 |
| D-01 | 表单/详情框架 | ✅ | `views/form/FormPage.tsx`、`FormDialog.tsx`：`groupByCategory/resolveFormLayout`；`views/form/DetailDialog.tsx`（分类 Tabs + Descriptions）；`pages/DefaultEntity/index.tsx` 表单路径分流 | add/detail 字段集；分组；3/2/1 响应式栅格；只读/详情；单对象页分流 |
| D-02 | 基础控件 | ✅ | `components/field/FieldControl.tsx`：`input/textarea/inputNumber/switch/password/date/datePicker/timePicker/select` | 文本/大文本/布尔/数字/日期/下拉/多选/密码 |
| D-03 | 完整 ItemType | ✅ | `FieldControl.tsx`：`LovSelect/LovSelectTable/AreaCascader/TimeSpanInput/IconSelector/JsonEditor/RichEditor/WangEditor/Uploader`；`utils/fieldControl.ts isFullWidthControl` | LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map；大文本全宽 |
| D-04 | 校验 | ✅ | `views/form/FormFieldItem.tsx`：`buildRules/needsRequiredRule`；`utils/fieldErrors.ts` + `utils/formErrors.ts`；`hooks/useUnsavedChanges.ts`（useBlocker+beforeunload）；`message.success` 保存反馈 | 必填（String 强制 + preset 覆盖）、fieldErrors 就地显示、只读、字段说明、未保存确认 |
| D-05 | 附件 | ✅ | `components/field/Uploader.tsx`；`api.page.uploadFile`；`/Cube/Image`、`/Cube/File` 预览/下载；`mapDataToFormValues` 回填 | 上传/预览/下载；文件字段回填 |
| D-06 | 单对象配置页 | ✅ | `views/config/ConfigPage.tsx`：`api.page.getPage` + `api.client.put`；`views/config/ConfigNav.tsx` 配置路由清单 | 读取/编辑/保存；按 Category Tabs；设置页复用同一组件 |
| E-01 | 工作台渲染 | ✅ | `pages/Home/index.tsx`：`createWorkbenchLoader/buildWorkbenchView/appendMonitorPoint`、KPI/快捷入口/系统信息/个人信息 | KPI/内容卡/监控曲线/快捷入口/个人信息/系统信息 |
| E-02 | 卡片布局 | ✅ | `pages/Home/index.tsx`：`createWidgetLayoutLoader`、`moveWidget`、隐藏/恢复、即时保存 | 拖动排序、隐藏/恢复、保存/重置 |
| E-03 | AI 诊断（独立入口） | 已废弃并移除（禁止恢复） | 原 `components/ai/AiDiagnose.tsx`、`pages/Home` 独立入口与专用 `/Admin/Index/AiDiagnose` SSE 已删除；系统健康诊断统一由 `components/ai/AiAssistant.tsx` 的「系统诊断」快捷指令（`POST /Ai/AiChat`）承接 | 工作台不再提供独立按钮/卡片/弹窗/抽屉或专用 SSE；回归见 `pages/Home/__tests__/HomePage.test.tsx`、`e2e/home.spec.ts`；**禁止恢复** |
| F-01 | 通知铃铛 | ✅ | `components/NotificationBell.tsx`：`notifyApi.count/recent`、`Badge`、查看全部 | 未读数 + 最近消息 + 查看全部 |
| F-02 | 消息中心 | ✅ | `views/notify/NotifyCenterPage.tsx`：分类/已读/时间/关键字筛选、标记已读/全部已读/处理/删除/通知偏好 | `/Notify/*` 直连 |
| F-03 | SSE 实时流 | ✅ | `hooks/useNotifyStream.ts`：`POST /Notify/StreamTicket` → `EventSource(/Notify/Stream?ticket=)`、指数退避重连、轮询兜底 | 断线重连 + 轮询 |
| F-04 | 移动端设备 | ✅ | `views/notify/NotifyCenterPage.tsx`：`registerDevice/unregisterDevice` | `/Notify/RegisterDevice\|UnregisterDevice` |
| G-01 | 个人中心 | ✅ | `pages/Profile/index.tsx`：`api.user.profile/updateProfile`、头像/显示名/角色/在线/登录次数/最近登录/IP/注册时间 | 资料编辑 + 统计 |
| G-02 | 改密/绑定 | ✅ | `pages/ProfileSecurity/index.tsx`：`changePassword/verifyContact/sendCode/binds/unbind` | 改密、绑定/换绑邮箱手机、第三方绑定/解绑 |
| G-03 | MFA 管理/关闭账号 | ✅ | `pages/ProfileSecurity/index.tsx`：`mfaStatus/mfaSetup/mfaActivate/mfaDisable/closeAccount` | 开启/关闭/二维码；注销账号二次确认 |
| H-01 | 通用实体页 | ✅ | `pages/DefaultEntity/index.tsx` + `views/list/EntityListPage.tsx`：全部按 `/meta` 渲染（列表/表单/树/只读） | 隐藏菜单实体按 meta 探测命中 |
| H-02 | 角色权限树 | ✅ | `views/list/components/PermissionDialog.tsx`：`/Admin/Role/PermissionTree` + `/Admin/Role/SavePermission`；`views/list/utils/permission.ts` | 菜单树 + 权限位 + 保存（行内入口） |
| H-03 | 用户角色分配 | ✅ | `views/form/FormDialog.tsx` + `utils/fieldControl.ts`：`roleId/roleIds` 序列化；E2E `user-form.spec.ts` 主角色/角色组 | 主角色 + 角色组（User 编辑表单） |
| H-04 | 设置中心 | ✅ | `views/config/ConfigNav.tsx`：6 个单对象（Core/Sys/Star/XCode/Cube/React）+ 4 个列表型（Sms/Mail/OAuth/AccessRule）；`ConfigPage` 复用 | Tabs/独立路由，按菜单切换 |
| H-05 | 文件管理 | ✅ | `views/file/FilePage.tsx`：浏览/上传/下载/删除/压缩/解压/复制/移动 | `/api/Admin/File/*` |
| H-06 | 特殊管理页 | ✅ | `views/db/DbPage.tsx`、`views/lov/LovPage.tsx`（手工定义 CRUD）、`views/widget/WidgetPage.tsx`、`views/notificationsend/NotificationSendPage.tsx`、`views/serverinfo/ServerInfoPage.tsx`；`views/list/index.tsx` 按路径分发 | 数据库/模型(配置页)/值集/定时作业(实体页)/部件/通知发送均有入口 |
| H-07 | 无 meta 降级 | ✅ | `utils/specialPage.ts`：`isSpecialApiPath`；`pages/DefaultEntity/index.tsx`：特殊页放行、`probe none` → `NotFoundPage`（含返回首页） | 已知接口型控制器都有专用页；未知路径友好 404 |
| I-01 | AI 助手 | ✅ | `components/ai/AiAssistant.tsx`：`features.ai.enabled`/`GetAiConfig` 门控、`POST /Ai/AiChat` SSE、`/Ai/OperationResult`、`aiContext`、Mermaid | 页面上下文 + 表单桥接 + Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `i18n/index.ts`：11 语言词典、`setLanguage`+reload、`applyLanguageAttributes`；`i18n/serverLanguages.ts`；`api/index.ts`：`Accept-Language` + `metaCacheScope` | 文案走 `t()`；菜单/实体名/字段/列头/Label/描述/枚举由后端按语言下发；RTL |
| J-02 | 体验 | ✅ | `EntityListPage`：`pageError` Result+重试、`Empty`/`Spin`；`utils/antdApp.ts` message；`modal.confirm` 危险确认；`PageHeader.buildListPermissions` 权限显隐 | 加载/空/错误/重试 + 操作反馈 + 二次确认 + 权限按钮 |
| J-03 | 401/403/429/令牌/SSE | ✅ | `api/index.ts`：`handleUnauthorized`、`handleResponseError`(403/429/5xx)、`tokenStorage` + `tokenHeaderPrefix:'Bearer '`；`useNotifyStream` 一次性 ticket | 令牌只走 Authorization；SSE 用 `StreamTicket` |
| J-04 | XSS/上传限制 | ✅ | `utils/safeLink.ts`：`sanitizeHtml/sanitizeMarkdownHtml/sanitizeRichHtml`；`components/ai/mermaidRenderer.ts`：`sanitizeMermaidCode`；`utils/uploadRules.ts`：`matchAccept/DEFAULT_UPLOAD_MAX_MB`；`views/form/detailValue.tsx` 已改用 `sanitizeRichHtml`（本次修复） | Markdown/AI/Mermaid/富文本详情统一净化；上传大小/类型提示 |
| J-05 | UI/UX 设计先行 | ✅ | `Doc/UI设计/设计稿/React/React-设计稿.html` + `React-设计说明.md`；`themes/index.ts`：`buildThemeConfig/applyTableCellCssVars`；`styles/global.css`：`--cube-*` 令牌 | 设计稿 + antd token + CSS 变量；非默认堆砌（自绘壳层/表格/工作台） |

## 本次修复

| 问题 | 文件 | 修复方式 | 验证 |
|------|------|----------|------|
| 详情弹窗的 HTML 字段用 `dangerouslySetInnerHTML` 直接注入，未做 XSS 净化（J-04 子能力"HTML 清理"） | `web/src/views/form/detailValue.tsx`、`web/src/utils/safeLink.ts` | 新增 `sanitizeRichHtml`（DOMPurify，保留 style、禁止 script/iframe/object/embed/form 与 on* 事件），详情 HTML 分支改用之；补单测 | `vitest safeLink` 4/4、`pnpm build`、E2E 185 passed |

## 本次移除（E-03 独立 AI 诊断入口）

| 项 | 位置 | 处理 | 验证 |
|----|------|------|------|
| 独立 AI 诊断入口、组件、专用 SSE 与仅为其服务的文案 | `web/src/pages/Home/index.tsx`、`web/src/components/ai/AiDiagnose.tsx`、`web/src/i18n/app/*.ts`、`web/src/i18n/__tests__/size.test.ts`、`Doc/*` | 删除工作台入口、抽屉组件、专用 `/Admin/Index/AiDiagnose` SSE 调用与 10 个专用文案键；保留 `components/ai/AiAssistant.tsx` 的「系统诊断」快捷指令；设计稿/设计说明/功能清单/架构设计/需求文档明确已废弃并禁止恢复；同步更新中英文工作台/暗色/移动端 README 截图（旧画面含已移除入口） | `HomePage.test.tsx` 7/7（含无独立入口断言）；全量单测 150 文件 1187/1187；`pnpm type-check`、`pnpm build` 通过；`home.spec.ts` 首页首例（含无独立入口断言）通过；浏览器验证 AI 助手「系统诊断」快捷指令仍可见 |
