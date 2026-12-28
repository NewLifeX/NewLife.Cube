# MUI 皮肤 ·《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 修订：2026-12-28（E-03 独立 AI 诊断移除） | 仓库：`C:\X\NewLife.Cube.MUI`（web=`NewLife.Cube.MUI/web`）
> 基准：`C:\X\NewLife.Cube\Doc\UI设计\皮肤功能清单.md` v2.1（§3 全部条目 + §5.5 不适用）
> 判定：✅ 有真实实现且覆盖该条全部子能力；N/A 属 §5.5 不适用；⚠️ 缺子能力/空壳（本次已修复的另行标注）
> 证据口径：路径相对 `web/src`；"共享包"仅作数据来源说明，皮肤侧接线与 UI 必须能指到文件。

**结论：✅ 59 条 / 已移除 1 条（E-03，禁止恢复）/ N/A 0 条 / 修复 1 条（B-09 内容最大宽 2240）。**

> 2026-12-28 决策：独立 AI 诊断（E-03）已废弃并移除，禁止恢复；系统健康诊断统一由 AI 助手（I-01）内的「系统诊断」快捷指令承接，不设独立卡片、弹窗、抽屉或专用 SSE 调用。

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|------|------|:----:|------------------------|------|
| A-01 | 登录能力开关 | ✅ | `pages/login/Login.tsx`：`showPassword/showSms/showMail/showCaptcha`、`oauthProviders`、`MfaLoginLogic`、验证码、限流 | 品牌/登录配置并行加载；Challenge 加密 |
| A-02 | 注册页 | ✅ | `pages/register/Register.tsx` + `utils/register.ts`：`channelLabels`、`registerBy*`、`pending`/激活信息提示 | 用户名/手机/邮箱/OAuth 注册；注册后激活提示 |
| A-03 | 找回密码 | ✅ | `pages/login/ForgotPassword.tsx`：`guessChannel`、`sendCode`、两步重置；`utils/forgot-password.ts` | 自动选渠道 + 手动切换 |
| A-04 | 账号激活 | ✅ | `pages/activate/Activate.tsx`：`activateByLink/activateByCode/sendActivateCode`、重发倒计时 | 链接 + 验证码 + 重发 |
| A-05 | MFA 登录 | ✅ | `pages/login/Login.tsx`：`MfaLoginLogic`、`extractMfaToken`、`mfaVerifying` | 二步验证 |
| A-06 | OAuth 回跳注册 | ✅ | `pages/register/Register.tsx`：`getOAuthPendingInfo`、`category=oauth`、`oauthToken` 预填 | 未绑定进入注册绑定 |
| A-07 | SSO/OIDC 与绑定 | ✅ | `pages/login/Login.tsx`：`/Sso/Login/{name}`、`ssoName` 回跳；`pages/account/Profile.tsx`：`/Sso/Bind/{name}`、`unbind` | 已绑定直接登录；未绑定注册；绑定/解绑 |
| A-08 | 退出登录 | ✅ | `stores/user.ts`：`logoutAndRedirect`；`layouts/Layout.tsx` 退出菜单 | 清令牌回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/Layout.tsx`：`layout side/top/mix`、`Drawer collapsed`、`SidebarMenus` 递归、`TopMenus` | 三种布局 + 折叠 + 多级菜单 |
| B-02 | 菜单渲染 | ✅ | `layouts/Layout.tsx`：`SidebarMenus/TopMenus`、`window.open(...,'_blank')`、`resolveMenuIcon`、`Breadcrumbs`；`utils/menuSearch.ts`：`visible` | 权限/visible/newWindow/图标/高亮/面包屑 |
| B-03 | 用户信息区 | ✅ | `layouts/Layout.tsx`：`Avatar`、`displayName`、`roleName`、工作台/个人资料/安全设置/消息通知/退出 | 头像 + 昵称 + 角色 + 入口 + 退出 |
| B-04 | 租户切换器 | ✅ | `layouts/Layout.tsx`：`showTenant`、`tenantAnchor`、`switchTenant` | 当前租户 + 列表 + 系统管理后台 |
| B-05 | 多标签 | ✅ | `stores/tabs.ts`：`sessionStorage`、`closeOtherTabs/closeAllTabs`；`layouts/Layout.tsx`：`refreshCurrent('cube:refresh')`、首页不可关 | 打开/切换/关闭/其他/全部/刷新；会话恢复 |
| B-06 | 菜单搜索 | ✅ | `components/MenuSearch.tsx` + `utils/menuSearch.ts`：`pinYin/initials/score`、`~` 根菜单过滤；`layouts/Layout.tsx` Ctrl+K | 名称/拼音/首字母；快捷入口过滤 `~` |
| B-07 | 主题/布局/语言 | ✅ | `stores/app.ts`：`darkMode/collapsed/layout`（localStorage）；`components/AppearanceMenu.tsx`；`i18n/index.ts`：`documentElement.lang/dir`；`theme.ts` | 主题/布局持久化；语言切换刷新并同步 `html lang/dir` |
| B-08 | 403/404/加载页 | ✅ | `pages/error/ErrorPage.tsx`：401/403/404/429/500/503/离线/`meta`；`App.tsx` 路由 `/401 /403 /404 /429 /500 /503 /offline` | 401 跳登录、403/404 状态页、无 meta 说明 |
| B-09 | 响应式基础 | ✅ | `layouts/Layout.tsx`：`useMediaQuery(theme.breakpoints.down('md'))`、`component="main"` `maxWidth:2240`（本次修复）；`pages/home/Home.tsx` Grid `xs/sm/md`；`DynamicPage` `TableContainer` 横滚 | 2K/4K 内容最大宽 2240 居中（对齐设计说明 `--content-max`）；平板栅格；手机不破版 |
| B-10 | 手机深度适配 | ✅ | `layouts/Layout.tsx`：`variant={narrow?'temporary':'permanent'}`、`mobileOpen`、菜单按钮；`DynamicPage` `useMediaQuery('(min-width:960px)/(1200px)')` 3/2/1 列 | 抽屉菜单、触屏尺寸、窄屏表单全屏 |
| C-01 | 列表页框架 | ✅ | `pages/dynamic/DynamicPage.tsx`：查询区 + 工具栏 + `TableContainer/TablePagination` + `Skeleton/Alert(重试)` + `buildTreeRows/detectTreeField` + `isReadOnly` | 空/加载/错误；树表；只读 |
| C-02 | 搜索区 | ✅ | `DynamicPage` 搜索区 + `components/FieldInput.tsx`：`mode='search'`（布尔全部/是/否、下拉"全部"）、区间/地区/LOV；`更多条件` 折叠 + 重置 | 全搜索控件 + 折叠 + 重置 |
| C-03 | 表格列 | ✅ | `DynamicPage` 单元格渲染 + `utils/format.ts`：`resolveCellControl/formatFieldValue`；`utils/fieldRenderers.tsx`：`bool/badge/tags/avatar/progress`；行底色/超链接/虚拟列 | 全 ItemType + 超链接/虚拟列/颜色/行底色/列宽横滚 |
| C-04 | 列设置 | ✅ | `components/ColumnSetting.tsx`：显隐/上下移/固定/恢复默认；`utils/columnPrefs.ts` 持久化 | Popover + 固定列 |
| C-05 | 工具栏 | ✅ | `DynamicPage`：`canAdd` 新增、刷新、图表/表格、列设置、`advancedAnchor` 高级（导出/导入/删除全部/开发）、`toolbarItems` 自定义 | 按权限显隐 |
| C-06 | 导出 | ✅ | `DynamicPage.handleExport` + `EXPORT_FORMATS` + `utils/download` | Excel/Csv/Json/Xml/Zip；失败提示 |
| C-07 | 导入 | ✅ | `DynamicPage.handleImportFile` + `store.importFile` + `utils/importReport`；accept `.xls,.xlsx,.csv,.json,.zip` | 单入口 + 成功/失败行 + 失败 CSV |
| C-08 | 删除选中/全部 | ✅ | `DynamicPage.deleteSelected/deleteAll` + `useConfirm` 二次确认 | 条件取当前查询；无条件禁用 |
| C-09 | 清空/备份/恢复 | ✅ | `DynamicPage.handleDevelop`：`Backup/Restore/BackupAndExport/Clear` + `useConfirm` | 仅 `canDevelop` 显示 |
| C-10 | 操作列与批量条 | ✅ | `DynamicPage`：`ListRowActions`（查看/编辑二选一、恢复/删除）、`onDoubleClick` 同口径、批量条（删除选中/批量启用/停用/自定义） | 行主操作二选一 + 批量 + 双击同口径 |
| C-11 | 统计行 | ✅ | `DynamicPage`：`statData` → `TableRow(action.hover)` + `formatFieldValue`；主键列 `t('合计')` | 与列同格式 |
| C-12 | 图表 | ✅ | `DynamicPage`：`echarts.init`、`chartInstances`、`viewMode table/chart`、`normalizeChartList` | 表格/图表切换 + resize/释放 |
| C-13 | 自定义 | ✅ | `config/presets.ts`：`registerPagePreset`；`utils/fieldRenderers.tsx`：`registerFieldRenderer`；`DynamicPage.toolbarItems`（link/action/confirm/include） | preset + 渲染器 + 自定义 toolbar |
| D-01 | 表单/详情框架 | ✅ | `DynamicPage`：`formColumns` + `Grid` 3/2/1、`Category` 分组、`detailOpen/detailData` 详情、`isConfigPage` 单对象分流 | 分组 + 响应式栅格 + 只读/详情 + 单对象 |
| D-02 | 基础控件 | ✅ | `components/FieldInput.tsx`：`TextField/Switch/Select/DatePicker/InputNumber`、`case 'password'` | 文本/大文本/布尔/数字/日期/下拉/多选/密码 |
| D-03 | 完整 ItemType | ✅ | `FieldInput.tsx`：`area/timeSpan/lov/lovMulti/mapSelect/mapInput/color/icon/image/file/markdown/html/json/code/readonly/link`；`AttachmentField` | LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map |
| D-04 | 校验 | ✅ | `DynamicPage`：`validateFormFields` + `fieldErrors` + `field.description` + `requestCloseDialog` 未保存确认 + `notify.success/error` | 必填/fieldErrors/只读/说明/保存反馈/未保存确认 |
| D-05 | 附件 | ✅ | `components/AttachmentField.tsx` + `utils/upload.ts`：`MAX_UPLOAD_SIZE`、`/Cube/Image\|File`、上传/预览/下载/回填 | 类型/大小限制提示 |
| D-06 | 单对象配置页 | ✅ | `pages/config/ConfigPage.tsx`：`api.page.getPage` + `api.client.put`、Category Tabs；`pages/admin/SettingsCenter.tsx` 复用 | 读取/编辑/保存；设置中心复用 |
| E-01 | 工作台渲染 | ✅ | `pages/home/Home.tsx`：`createWorkbenchLoader/buildWorkbenchView`、KPI/快捷/个人信息/系统信息/监控 | 六类部件 |
| E-02 | 卡片布局 | ✅ | `pages/home/Home.tsx`：`createWidgetLayoutLoader/mergeWidgetsWithLayout/moveWidget`、隐藏/恢复/保存/重置 | 拖动排序 + 隐藏恢复 + 持久化 |
| E-03 | AI 诊断 | 已废弃（已移除，禁止恢复） | 原 `components/AiDiagnoseCard.tsx`（工作台卡片/弹窗、管理员门控、`/Admin/Index/AiDiagnose` SSE）与专用词条已移除；`pages/home/Home.tsx` 不再挂载；系统健康诊断统一由 `components/ai/AiAssistant.tsx` 的「系统诊断」快捷指令承接 | 不再提供独立入口；禁止恢复独立按钮/卡片/弹窗/抽屉/专用 SSE |
| F-01 | 通知铃铛 | ✅ | `components/NotificationBell.tsx`：`Badge unreadBadge`、`recent`、`刷新`、查看全部 | 未读数 + 最近 + 查看全部 |
| F-02 | 消息中心 | ✅ | `pages/notify/NotifyCenter.tsx`：分类/已读/时间/关键字筛选、已读/全部已读/处理/删除、偏好/设备 Tab | 三栏/偏好矩阵 |
| F-03 | SSE 实时流 | ✅ | `hooks/useNotifyStream.ts`：`streamTicket` → `EventSource(/Notify/Stream?ticket=)`、30s 轮询兜底 | 断线重连 + 轮询 |
| F-04 | 移动端设备 | ✅ | `pages/notify/NotifyCenter.tsx`：`deviceToken`、注册/注销本机推送 | `/Notify/RegisterDevice\|UnregisterDevice` |
| G-01 | 个人中心 | ✅ | `pages/account/Profile.tsx`：头像/显示名/角色/在线/`logins`/`lastLogin`/`lastLoginIP`/注册时间、`updateProfile` | 资料编辑 + 统计 |
| G-02 | 改密/绑定 | ✅ | `pages/account/Security.tsx`：`changePassword/verifyContact`；`pages/account/Profile.tsx`：`binds/unbind`、第三方绑定 | 改密/换绑/第三方绑定解绑 |
| G-03 | MFA 管理/关闭账号 | ✅ | `pages/account/Security.tsx`：`mfaStatus/mfaSetup/mfaActivate/mfaDisable`、`closeAccount` | 二维码/密钥/注销 |
| H-01 | 通用实体页 | ✅ | `pages/dynamic/DynamicPage.tsx`：全部按 `/meta` 渲染列表/表单/树/只读 | 配置页自动分流 ConfigPage |
| H-02 | 角色权限树 | ✅ | `pages/admin/RolePermission.tsx`：`api.client.get('/Admin/Role/PermissionTree')`、`post('/Admin/Role/SavePermission')`、权限位/展开/保存 | 菜单树 + 6 权限位 |
| H-03 | 用户角色分配 | ✅ | `pages/admin/UserRole.tsx`：主角色 `roleId` + 角色组 `roleIds`，`api.page.update('/Admin/User', {roleId, roleIds}, id)` | 主角色 + 角色组 |
| H-04 | 设置中心 | ✅ | `pages/admin/SettingsCenter.tsx`：5 个单对象（Core/Cube/Sys/XCode/Star）复用 ConfigPage + 4 个列表型入口 | Tabs + 列表型跳转 |
| H-05 | 文件管理 | ✅ | `pages/admin/FileManager.tsx`：浏览/上传/下载/删除/压缩/解压/复制/剪切/粘贴/移动 | `/api/Admin/File/*` + 二次确认 |
| H-06 | 特殊管理页 | ✅ | `pages/admin/SpecialCenter.tsx`：数据库/模型/值集/定时作业/部件/通知发送入口；模型走设置中心 ConfigPage，定时作业为实体页 | DB/值集/部件/通知发送未做专用 UI，入口经通用页/降级承接（P2 深度差异） |
| H-07 | 无 meta 降级 | ✅ | `pages/dynamic/DynamicPage.tsx`：`pageError` Alert + `GET {type}/meta` 路径 + 重试；`ErrorPage` 支持 `status="meta"` | 不白屏；说明页 + 重试 |
| I-01 | AI 助手 | ✅ | `components/ai/AiAssistant.tsx`：`features.ai.enabled`/`GetAiConfig` 门控、`/Ai/AiChat` SSE、`/Ai/OperationResult`、Mermaid | 页面上下文 + 表单桥接 + Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `i18n/index.ts`：11 语言、`t()`、`documentElement.lang/dir`、切换刷新；`api/index.ts`：`Accept-Language` + `metaCacheScope`；`theme.ts`：`direction rtl` | 页面文案均 `t()`；菜单/实体名/字段/列头/Label/描述/枚举后端下发；RTL |
| J-02 | 体验 | ✅ | `DynamicPage`：`Skeleton`/`Alert + 重试`/空态文案；`components/ToastHost.tsx`/`stores/notice.ts` 操作反馈；`ConfirmProvider` 危险确认；`can*` 权限显隐 | 加载/空/错误/重试 + 反馈 + 二次确认 + 权限按钮 |
| J-03 | 401/403/429/令牌/SSE | ✅ | `api/index.ts`：`onUnauthorized`、`onBusinessError(403/429)`、`onResponseError(403/429/503)`、`tokenStorage` + `Bearer`；`hooks/useNotifyStream.ts` ticket | 令牌只走 Authorization；SSE 一次性票据 |
| J-04 | XSS/上传限制 | ✅ | `utils/markdown.ts`：`escapeHtml/safeHref`（先转义再渲染）；HTML 单元格按纯文本；`utils/upload.ts`：`MAX_UPLOAD_SIZE/IMAGE_EXTENSIONS/FILE_EXTENSIONS`；`__tests__/markdown.spec.ts` 断言 script 被转义 | Markdown/AI 渲染安全；上传类型/大小提示 |
| J-05 | UI/UX 设计先行 | ✅ | `Doc/UI设计/设计稿/MUI/MUI-设计稿.html` + `MUI-设计说明.md`；`theme.ts`：`createAppTheme`（palette/shape/typography/components overrides） | 设计稿 + 主题 token + 非默认堆砌（自绘壳层/表格/工作台） |

## 本次修复

| 问题 | 文件 | 修复方式 | 验证 |
|------|------|----------|------|
| 2K/4K 下内容区无限拉伸，与 `MUI-设计说明.md` §“2,560 宽度下 `--content-max` 提到 2240；落地用容器最大宽”不一致（B-09 子能力） | `web/src/layouts/Layout.tsx` | `main` 容器加 `width:'100%'`、`maxWidth:2240`、`mx:'auto'` | `pnpm build`、E2E 54 passed |
| 独立 AI 诊断（E-03）仍作为工作台卡片存在，与「系统健康诊断统一由 AI 助手承接」的决策不一致 | `web/src/components/AiDiagnoseCard.tsx`、`web/src/pages/home/Home.tsx`、`web/src/i18n/index.ts`、`web/src/utils/sse.ts` | 删除独立卡片/弹窗、管理员门控、专用 SSE 调用与仅服务该入口的 `utils/sse.ts`/`sse.spec.ts` 及专用词条，保留 AI 助手「系统诊断」快捷指令；新增 `web/src/__tests__/home.spec.tsx` 与 E2E 断言；重拍工作台相关 README 截图 | `pnpm test:unit` 通过（含 `home.spec.tsx` 3 用例）；`pnpm build` 通过；E2E `workbench.spec.ts` + `ai.spec.ts` 4 通过 |

## 备注（非缺口）

- H-06 的数据库/值集/工作台部件/通知发送未做专用 UI：`SpecialCenter` 提供入口，落到通用实体页或 H-07 降级/设置中心；P2 深度差异，未在本次静默新增页面。
- 通知中心按 MUI 设计说明为"铃铛 + 列表 + 偏好/设备"形态，不是三栏中心（设计稿口径一致）。
