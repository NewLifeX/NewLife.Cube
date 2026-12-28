# Angular 皮肤 ·《皮肤功能清单》60 条逐条取证

> 审计日期：2026-12-04 | 仓库：`C:\X\NewLife.Cube.Angular`（web=`NewLife.Cube.Angular/web`）
> 基准：`C:\X\NewLife.Cube\Doc\UI设计\皮肤功能清单.md` v2.1（§3 全部条目 + §5.5 不适用）
> 判定：✅ 有真实实现且覆盖该条全部子能力；已废弃 = 能力已移除且禁止恢复；N/A 属 §5.5 不适用；⚠️ 缺子能力/空壳
> 证据口径：路径相对 `web/src/app`；"共享包"仅作数据来源说明，皮肤侧接线与 UI 必须能指到文件。
> 2026-12-28 复核：独立 AI 诊断（原 E-03）已废弃并移除，禁止恢复；工作台无独立入口，系统健康诊断改由 AI 助手「系统诊断」快捷指令承接（`components/ai-assistant.component.ts`，`ai.quickDiagnose`/`ai.promptDiagnose`）。

**结论：✅ 59 条 / 已废弃并移除 1 条（E-03，禁止恢复）/ N/A 0 条 / ⚠️ 0 条（J-01 已于 2026-12-04 补齐：`TranslatePipe` + 849 条 zh/en 词表，其余 9 语言回落 en-US）。**

| 编号 | 能力 | 判定 | 证据（文件:关键符号） | 备注 |
|------|------|:----:|------------------------|------|
| A-01 | 登录能力开关 | ✅ | `pages/login/login.component.ts`：`abilities.password/sms/mail/captcha`、`showPassword/showSms/showMail`、验证码刷新、`rateLimitCountdown`、MFA 弹窗 | 品牌/语言随 `/Cube/Site`、`/Auth/LoginConfig`；密码 Challenge 加密 |
| A-02 | 注册页 | ✅ | `pages/register/register.component.ts` + `utils/register.ts`：用户名/手机/邮箱/OAuth 注册、`sendCode`、激活提示 | 按 `register.*` 控制渠道；注册后待激活 |
| A-03 | 找回密码 | ✅ | `pages/forgot-password/forgot-password.component.ts`：`guessChannel`、`sendCode`、`resetPassword` 两步；`utils/forgot-password.ts` | 短信/邮件渠道自动识别 + 手动切换 |
| A-04 | 账号激活 | ✅ | `pages/activate/activate.component.ts` + `utils/activate.ts`：`activateByLink/activateByCode/sendActivateCode`、重发倒计时 | 链接激活 + 验证码激活 + 重发 |
| A-05 | MFA 登录 | ✅ | `pages/login/login.component.ts`：`MfaLoginLogic`、MFA 弹窗与错误提示；`utils/auth.ts extractMfaToken` | `mfa_required` 进入二步验证；令牌存 sessionStorage 可恢复 |
| A-06 | OAuth 回跳注册 | ✅ | `pages/oauth-register/oauth-register.component.ts` + `utils/oauth.ts`、`utils/register.ts`：`getOAuthPendingInfo`、`category=oauth`、预填 | 顶层 `/oauth/register?token=`；未绑定进入注册 |
| A-07 | SSO/OIDC 与绑定 | ✅ | `utils/oauth.ts`：`buildSsoLoginUrl/buildSsoUnbindUrl`；`pages/login/login.component.ts` `/Sso/Login`；`pages/account/security.component.ts` 第三方解绑 | 登录页/独立入口跳转；安全中心绑定/解绑 |
| A-08 | 退出登录 | ✅ | `layouts/layout.component.ts`：`handleLogout`；`services/user.service.ts`：`tokenManager.clearToken` | 清状态回登录页 |
| B-01 | 布局/多级菜单/折叠 | ✅ | `layouts/layout.component.ts`：`layoutMode side/top/mix`、`nz-sider nzCollapsible`、`nz-drawer`；`services/app.service.ts` 持久化 | 三种布局；多级菜单；侧栏折叠 |
| B-02 | 菜单渲染 | ✅ | `components/menu-items.component.ts`：递归 `nz-submenu`、`routerLink`、新窗口；`utils/menu-icon.ts`：`filterVisibleMenus/menuIcon/opensInNewWindow`；`layouts/layout.component.ts` `nz-breadcrumb` | 权限过滤/visible/newWindow/图标/高亮/面包屑 |
| B-03 | 用户信息区 | ✅ | `layouts/layout.component.ts`：`nz-avatar`、`displayName()`、`roleName`、工作台/个人中心/安全中心/通知/退出 | 头像 + 昵称 + 角色 + 入口 + 退出 |
| B-04 | 租户切换器 | ✅ | `layouts/layout.component.ts`：`tenantOptions`、`switchTenant`、`currentTenantLabel`、`tenant.admin` | 当前租户 + 列表 + 系统管理后台；切换后刷新 |
| B-05 | 多标签 | ✅ | `layouts/layout.component.ts`：`TABS_KEY`、`sessionStorage`、`reloadTab/closeOthers/closeAll`；`/home` 固定不可关 | 打开/切换/关闭/其他/全部/刷新；会话恢复 |
| B-06 | 菜单搜索 | ✅ | `components/menu-search.component.ts` + `utils/menu-search.ts`：`findMenuChain/score`；`layouts/layout.component.ts` `~` 快捷入口过滤 | 名称/拼音/首字母；Ctrl+K；`~` 根菜单只进快捷入口 |
| B-07 | 主题/布局/语言 | ✅ | `services/app.service.ts`：`toggleDarkMode/setLayout/setLanguage`（localStorage）、`applyDocumentLanguage`；`styles.css` 明暗令牌 | 主题/布局持久化；语言切换刷新并同步 `html lang/dir` |
| B-08 | 403/404/加载页 | ✅ | `pages/error/error.component.ts`：401/403/404/429/500/503/offline + 倒计时；`app.routes.ts error/:status`；`layouts/layout.component.ts bootError` | 401 跳登录、403/404 状态页、启动失败重试 |
| B-09 | 响应式基础 | ✅ | `styles.css`：`@media 1199/991/959/767`；`pages/dynamic/dynamic-page.component.ts`：`[nzScroll]="{x: tableScrollX}"`、`nz-col 24/24/12/8`；`layouts` `isNarrow` | 2K/4K 流式无溢出；平板 2 列/手机单列；表格横滚 |
| B-10 | 手机深度适配 | ✅ | `layouts/layout.component.ts`：`shouldAutoCollapseSidebar(window.innerWidth)`、`isNarrow`、`nz-drawer`；`styles.css` 手机断点 | 抽屉菜单、窄屏自动折叠、触屏可操作 |
| C-01 | 列表页框架 | ✅ | `pages/dynamic/dynamic-page.component.ts`：搜索区/工具栏/`nz-table`/分页/`nz-empty`/`pageError`+重试、`buildTreeRows/detectTreeField`、`isReadOnly` | 查询区+工具栏+表格+分页；空/加载/错误+重试；树表；只读页 |
| C-02 | 搜索区 | ✅ | `dynamic-page` 搜索区 + `components/field-input.component.ts` 搜索模式；`utils/search.ts`；`utils/cell.ts dictionaryText` | 布尔单选、枚举单选/多选、数据源单选/多选、日期/数值区间、地区级联、LOV；折叠/重置 |
| C-03 | 表格列 | ✅ | `components/table-cell.component.ts` + `utils/cell.ts`：`cellText/cellClass/attachmentUrl`、超链接/虚拟列/HTML；`utils/columns.ts` 列宽/对齐 | 全 ItemType + 超链接/虚拟列/颜色/行底色/列宽横滚 |
| C-04 | 列设置 | ✅ | `components/column-setting.component.ts`：显隐、`draggable` 排序、`fixed left/right`、恢复默认；`services/prefs.service.ts` 持久化 | 固定列 + 本地持久化 |
| C-05 | 工具栏 | ✅ | `dynamic-page`：`canAdd` 新增、刷新、图表、列设置、`customToolbar`、删除全部、`canDevelop` 高级、导出/导入；`can*` 权限显隐 | 添加/导入/导出/刷新/图表/高级齐全；高级仅开发模式 |
| C-06 | 导出 | ✅ | `dynamic-page`：`exportOptions/handleExport`（Excel/Csv/Json/Xml/Zip）；`E2ETest/tests/import-export.spec.ts` 真实下载 | 文件流下载；失败提示 |
| C-07 | 导入 | ✅ | `dynamic-page`：`onImportFile/importResult`、`importAccept`（含 .zip）；`utils/import-result.ts` 成功/失败行 + 失败 CSV | 单入口自动识别；Zip 已 E2E |
| C-08 | 删除选中/删除全部 | ✅ | `dynamic-page`：`handleBatchDelete`、`confirmDeleteAll`（条件文本 + 二次确认）、`deleteSelect/deleteAll` | 条件取当前查询；无条件禁用"删除全部" |
| C-09 | 清空/备份/恢复 | ✅ | `dynamic-page`：`developActions`（Backup/Restore/BackupAndExport/Clear）、`canDevelop`、`window.confirm` | 仅开发模式+系统管理员；二次确认 |
| C-10 | 操作列与批量条 | ✅ | `dynamic-page`：操作列（查看/编辑二选一，权限/角色、恢复/删除）、`batch-bar`（删除选中/批量启用/停用/自定义）、`onRowDblclick` | 行主操作二选一 + 批量启用/停用/删除 + 自定义 |
| C-11 | 统计行 | ✅ | `dynamic-page`：`statData`、`<tr class="stat-row">`、`statText(field)`；`utils/cell.cellText` | 与列同格式；主键列"总计" |
| C-12 | 图表 | ✅ | `dynamic-page`：`viewMode`、`chartList`、`echarts.init/disposeCharts/resizeHandler`；`normalizeChartList` | 表格/图表切换；resize；切回释放 |
| C-13 | 自定义 | ✅ | `dynamic-page`：`customToolbar/customBatch`、`applyFieldPreset/getPagePreset`、`preset.treeBy`；`utils/tree.ts` | toolbar 链接/请求、preset、字段渲染 |
| D-01 | 表单/详情框架 | ✅ | `dynamic-page`：`formGroups/groupFields`、`nz-col xs24/md12/xl8`、`detailVisible/detailFields` 详情弹窗、`configMode` 单对象分流 | 分组 + 3/2/1 栅格 + 只读/详情 + 单对象页 |
| D-02 | 基础控件 | ✅ | `components/field-input.component.ts`：`@switch(widgetType)` 文本/textarea/switch/number/date/datetime/select/password | 8 类基础控件齐全 |
| D-03 | 完整 ItemType | ✅ | `field-input.component.ts`：`area/timeSpan/lov/lovMulti/mapSelect/mapInput/color/icon/image/file/markdown/html/json/code/readonly/link`、`validateUpload` | LOV/地区/时长/文件/图片/富文本/Markdown/Json/颜色/图标/Map；大文本全宽 |
| D-04 | 校验 | ✅ | `dynamic-page`：`validateRequiredFields`、`fieldErrors`、`field.description` 说明、`dirty/unsavedVisible` 未保存弹窗、`message.success` | 必填/fieldErrors/只读/说明/保存反馈/未保存确认 |
| D-05 | 附件 | ✅ | `field-input.component.ts`：`pickFile/onFileSelected`、`api.page.uploadFile`、`attachmentUrl`、`FILE_ACCEPT/IMAGE_ACCEPT`；`utils/sanitize.validateUpload` | 上传/预览/下载；文件字段回填 |
| D-06 | 单对象配置页 | ✅ | `dynamic-page`：`configMode` + `handleConfigSave`（PUT）；`pages/admin/settings.component.ts` 设置中心复用 | 读取/编辑/保存；`GET {type}` + `PUT {type}` |
| E-01 | 工作台渲染 | ✅ | `pages/home/home.component.ts`：`createWorkbenchLoader/buildWorkbenchView`、KPI/监控/快捷入口/个人信息/系统信息 | 六类部件齐全 |
| E-02 | 卡片布局 | ✅ | `pages/home/home.component.ts`：`createWidgetLayoutLoader/buildWidgetLayout/mergeWidgetsWithLayout/moveWidget`、编辑布局/保存/重置/隐藏 | 拖动排序 + 隐藏/恢复 + 保存/重置 |
| E-03 | AI 诊断（已废弃） | 已废弃 / 已移除 | 工作台 `pages/home/home.component.ts` 无诊断按钮、卡片或专用 SSE 调用；`services/ai.service.ts` 无 `diagnose()`；`utils/i18n.ts` 已清除专用词条；`tests/home-ai-diagnose.test.ts` 回归断言 | 2026-12-28 废弃并移除，禁止恢复；系统健康诊断由 AI 助手「系统诊断」快捷指令（`components/ai-assistant.component.ts`，`ai.quickDiagnose`/`ai.promptDiagnose`）承接 |
| F-01 | 通知铃铛 | ✅ | `components/notify-bell.component.ts` + `services/notify.service.ts`：`count/recent`、未读徽标、查看全部 | 未读数 + 最近消息 + 全部已读 |
| F-02 | 消息中心 | ✅ | `pages/notify/notify.component.ts`：分类/已读/时间/关键字筛选、标记已读/全部已读/处理/删除/通知偏好矩阵 | 三栏布局 + 偏好保存 |
| F-03 | SSE 实时流 | ✅ | `services/notify.service.ts`：`startStream` → `POST /Notify/StreamTicket` + `EventSource(/Notify/Stream?ticket=)`、断线重连、轮询兜底 | 一次性票据；`lastId` 增量 |
| F-04 | 移动端设备 | ✅ | `pages/notify/notify.component.ts`：`registerDevice/unregisterDevice`（`/Notify/RegisterDevice\|UnregisterDevice`） | 本机设备注册/注销 |
| G-01 | 个人中心 | ✅ | `pages/account/profile.component.ts`：头像/显示名/角色/在线/`logins/lastLogin/lastLoginIp/registerTime`、`updateProfile` | 资料编辑 + 统计 |
| G-02 | 改密/绑定 | ✅ | `pages/account/security.component.ts`：`changePassword/verifyContact`、`binds.connects/oAuthItems`、`unbind` | 改密、绑定/换绑、第三方解绑 |
| G-03 | MFA 管理/关闭账号 | ✅ | `pages/account/security.component.ts`：`mfaStatus/startMfaSetup/disableMfa`、`closeAccount` | 二维码/密钥/验证码；注销账号 |
| H-01 | 通用实体页 | ✅ | `pages/dynamic/dynamic-page.component.ts`：全部按 `/meta` 渲染列表/表单/树/只读 | 隐藏菜单实体同样走 meta |
| H-02 | 角色权限树 | ✅ | `pages/admin/permission.component.ts`：`admin.permissionTree`、`buildPermissionTree/buildPermissionString`、6 权限位；`utils/permission-tree.ts` | 菜单树 + 权限位 + 保存 |
| H-03 | 用户角色分配 | ✅ | `pages/admin/user-role.component.ts`：主角色 `roleId` 单选 + 角色组 `roleIds` 多选，`api.page.update` | 主角色 + 角色组 |
| H-04 | 设置中心 | ✅ | `pages/admin/settings.component.ts`：`SETTING_SECTIONS` 5 个单对象（内嵌 ConfigPage 表单）+ 4 个列表型入口 | Tabs + 独立路由 `/admin/settings/:section` |
| H-05 | 文件管理 | ✅ | `pages/admin/file-manager.component.ts`：浏览/上传/下载/删除/压缩/解压/复制/移动（`/api/Admin/File/*`） | 危险操作二次确认 |
| H-06 | 特殊管理页 | ✅ | `pages/admin/tools.component.ts` 入口；`pages/cube/cron-job.component.ts`、`pages/cube/widget.component.ts` 专用页；模型走设置中心 ConfigPage | DB/值集/通知发送为入口 + 通用页/降级承接（P2 深度差异） |
| H-07 | 无 meta 降级 | ✅ | `dynamic-page`：`detectSpecialPage`、`degrade` 说明卡（请求路径/原因/返回首页/维护工具） | 不白屏、不硬 404 |
| I-01 | AI 助手 | ✅ | `components/ai-assistant.component.ts`：`/Cube/GetAiConfig` `AISwitch` 门控、`/Ai/AiChat` SSE、页面上下文、Mermaid；`services/ai.service.ts` | 页面上下文 + 表单桥接 + Markdown/Mermaid |
| J-01 | 全页面多语言 | ✅ | `utils/translate.pipe.ts`（管道名 `t`，非 pure，切换即时刷新）+ `utils/i18n.ts`（zh-CN/en-US 849 条，兜底链 当前语言→en-US→zh-CN→key）、`services/i18n.service.ts`（11 语言）、`applyDocumentLanguage`、`Accept-Language`；页面文案全部走词条：login/register/forgot/activate/oauth/mfa、dynamic 列表与表单、detail、home、notify、account、admin、cube、error | 其余 9 语言缺词条回落 en-US（单测断言不显示 key）；菜单/实体名/列头/Label/描述由后端下发；RTL 生效 |
| J-02 | 体验 | ✅ | `dynamic-page`：`pageError` + 重试、`nz-empty`、`NzMessage`、`nz-popconfirm`/`nz-modal` 危险确认、`can*` 权限按钮 | 加载/空/错误/重试 + 反馈 + 二次确认 + 权限显隐 |
| J-03 | 401/403/429/令牌/SSE | ✅ | `services/api.service.ts`：`onUnauthorized→UNAUTHORIZED_EVENT`、`onResponseError→HTTP_ERROR_EVENT`；`layouts/layout.component.ts` 403/429 提示；`utils/http.ts resolveError`；`api.service` 注释与共享包 `tokenManager` 仅走 Authorization；`notify.service` 票据 SSE | 401 跳登录、403/429 提示、令牌走 Authorization、SSE 用 ticket |
| J-04 | XSS/上传限制 | ✅ | `utils/sanitize.ts`：`BLOCK_TAGS/ALLOWED_TAGS/sanitizeHtml/validateUpload`；`utils/markdown.ts`、`utils/mermaid.ts` | HTML/Markdown/Mermaid 净化 + 上传类型/大小 |
| J-05 | UI/UX 设计先行 | ✅ | `Doc/UI设计/设计稿/Angular/Angular-设计稿.html` + `Angular-设计说明.md`；`styles.css`：`--fs-*/--sp-*/--radius-*/--brand/--success` 令牌；组件自有样式 | 设计稿 + 设计令牌 + 非默认组件堆砌 |

## 本次修复的条目（原缺口已闭环）

| 编号 | 原缺口 | 修复 |
|------|--------|------|
| J-01 | 页面自有文案未走词表（login ~51 处、dynamic ~55 处、security ~62 处、home/notify/admin 同类硬编码） | 新增 `utils/translate.pipe.ts`（管道名 `t`，非 pure，切换即时刷新）；`utils/i18n.ts` 补到 zh-CN/en-US **849 条**（新增 664），其余 9 语言缺词条回落 en-US→zh-CN；跨 18 个页面/组件（login/register/forgot/activate/oauth-register/mfa/dynamic/detail/home/notify/account/admin/cube/error/AI）把文案改为词条；校验工具、单元格布尔、导入失败 CSV 列头同样本地化；补单测断言"缺词条不显示 key"。E2E 新增 2 条（登录页正文、登录后正文随语言切换） |
| J-02 相关 | 受限用户工具栏权限竞态：用户信息晚到导致按钮全显 | `auth`/`layout` 改为拿到用户信息后再判定 `can*`，E2E 稳定 |

## 2026-12-28 复核修正

| 编号 | 修正 | 依据 |
|------|------|------|
| E-03 | 判定由「✅ 已实现」改为「已废弃 / 已移除」，并明确禁止恢复 | 独立 AI 诊断入口、`/api/Admin/Index/AiDiagnose` 调用与专用词条已从 Angular 皮肤移除；工作台无独立诊断按钮或卡片；`tests/home-ai-diagnose.test.ts` 与 E2E `workbench.spec.ts` 增加回归断言；系统健康诊断由 AI 助手「系统诊断」快捷指令承接 |

## 备注（非缺口）

- H-06 的 DB/值集/通知发送未做专用 UI：数据库 `/api/Admin/Db`、值集 `/api/Admin/Lov`、通知发送 `/api/Admin/NotificationSend` 目前经维护工具入口进入通用页或 H-07 降级页；P2 深度差异，已在矩阵备注标明。
- 表单/列表的实体名、列头、Label、描述、枚举来自后端 `/meta`（`Accept-Language` 决定语言），语言切换后整页刷新重新拉取，E2E `language.spec.ts` 已覆盖。
- `app.routes.ts` 的 `data.title` 无消费方（死元数据）；后端下发文案与 ng-zorro 内置文案不在皮肤词表范围。
