# ElementUI 皮肤设计说明（MVC）

> 版本：v1.0 | 日期：2026-12-03
> 配套：[ElementUI-设计稿.html](ElementUI-设计稿.html)
> 依据：[设计稿 README](../README.md)、[皮肤功能清单](../../皮肤功能清单.md)、[皮肤设计规范](../../皮肤设计规范.md)
> 结论先说：本稿是 **MVC 服务端渲染皮肤** 的可实施规格，保持 Element UI 2.15 经典视觉（#304156 侧栏 + #409eff 主色）；框架已停止维护，迁移 Element Plus + Vue 3 是必走路线，本稿用令牌与结构把迁移成本压到最低。

---

## 1. 概述

### 1.1 定位

ElementUI 皮肤属于魔方**第二代 MVC 皮肤**（Razor 服务端渲染），不是 SPA。设计稿覆盖 9 屏：

登录与账号、壳层与导航、列表页、表单与详情、工作台、通知、个人中心与安全、系统管理、状态页。

- **设计稿即规格**：结构、字段、状态、交互按屏幕逐项映射到 Razor 视图。
- **只做 MVC 能做的事**：无多标签、无表格/图表视图切换、无前端路由；表单是独立 Razor 页，不是弹窗（设计稿允许简单弹窗，但本皮肤按独立页）。
- **视觉方向**：保留 Element UI 经典后台视觉，不引入新图标体系，降低未来迁移成本。

### 1.2 非目标

- 不实现 SPA 专属项：多标签（B-05）、表格/图表视图切换（C-12 的 SPA 形态）、前端路由分享直达。
- 不新增业务接口，不虚构端点；设计稿注释里的 URL 全部来自现有控制器。
- 不改造现有皮肤代码；本稿只作为后续实施的规格。

### 1.3 本次自主取舍（记录）

| 取舍 | 原因 |
|------|------|
| 图形验证码显示为“设计保留位” | 登录页需要该控件位，但 MVC 后端当前没有图形验证码端点；落地时按配置隐藏，待后端补齐后启用 |
| 注册按“登录页内 Tab”设计 | MVC 的注册是登录页上的注册 Tab，没有独立 GET 注册页；避免链接到不存在的路由 |
| 短信/邮箱登录、MFA、OAuth 回跳、关闭账号统一标“API 版专属，本项目不实现” | 与 MVC 实际能力一致，避免把 API 版能力误画成已实现 |
| 暗色主题作为可选预览 | 规范 §9.2 为“可选”；实现时覆盖 Element 令牌即可，不作为本期硬需求 |
| 390px 为画布模拟，不是独立手机版 | MVC 只要求窄屏不破版、菜单可展开、操作可达（规范 §3.4.1） |

---

## 2. 技术栈与版本（含 EOL 事实）

### 2.1 版本矩阵

| 组件 | 版本 | 说明 |
|------|------|------|
| Element UI | **2.15.14** | 官方**终版**，无后续功能与安全修复 |
| Vue | **2.7.16** | Vue 2 已于 **2023-12-31 EOL**（官方停止维护） |
| FontAwesome | 6.7.2 | 仅补品牌/第三方入口图标，不参与菜单图标体系 |
| ECharts | 6.1.0 | 工作台趋势图与角色分布图 |
| 运行方式 | Razor + 服务端渲染 | 皮肤资源在 `NewLife.Cube.ElementUI/wwwroot/Content/elementui/` |

> 设计稿把 CDN 版本固定为上述值，保证任何评审者双击打开看到的视觉一致；皮肤实际资源仍走本地 `element.css / vue.min.js / element.min.js / axios.min.js / moment.min.js`。

### 2.2 EOL 风险

1. **无安全补丁**：Vue 2 与 Element UI 2.15 不再接收漏洞修复，长期暴露在浏览器新特性、XSS 绕过与依赖链风险下。
2. **生态停更**：新组件、图标、无障碍修复不会再有；第三方库逐步只支持 Vue 3。
3. **招聘与维护成本**：新同学更熟悉 Vue 3 / Element Plus；老栈知识逐年贬值。
4. **浏览器兼容漂移**：未来浏览器升级可能破坏旧构建产物，且无上游修复。

**结论**：ElementUI 皮肤可作为存量系统维持，但不建议新项目采用；新增功能应评估迁移窗口，避免在 EOL 栈上做大规模扩展。

### 2.3 迁移路线（推荐）

```
现状：Vue 2.7 + Element UI 2.15（Razor 服务端渲染）
  ↓ 第一步：隔离（低风险，可立即做）
令牌抽离 + 组件封装 + 统一图标映射 + 禁止视图里写业务逻辑
  ↓ 第二步：逐屏迁移（中风险）
Element Plus 2.x + Vue 3，按 9 屏逐屏替换；Razor 外壳保持不变
  ↓ 第三步：路线收敛（按项目规划）
继续 MVC（Razor + Element Plus）或迁到官方 SPA（Vue 3 + Element Plus + @newlifex/cube）
```

**降低迁移成本的三条硬约束**（本稿已遵守）：

1. **视觉令牌不变**：主色、侧栏、圆角、间距、表格内边距全部用 CSS 变量，迁移时先换变量再换组件。
2. **结构不变**：9 屏的信息架构、字段顺序、分组、权限位、状态文案不变，只替换实现。
3. **不深度绑定 Element 私有 API**：不依赖 `slot-scope` 的复杂写法、不把业务逻辑放进视图、图标值统一存跨皮肤名称。

---

## 3. 设计令牌

实现时迁入皮肤样式表（建议 `Content/elementui/css/tokens.css`，再由 `layout.css` 引用）。

### 3.1 色彩

| 令牌 | 值 | 用途 |
|------|----|------|
| `--brand` | `#409eff` | 主色：按钮、链接、选中态、进度 |
| `--brand-light` | `#ecf5ff` | 选中浅底、权限徽标 |
| `--brand-hover` / `--brand-active` | `#66b1ff` / `#3a8ee6` | hover / active |
| `--sidebar-bg` | `#304156` | 侧栏底色（Element 经典） |
| `--sidebar-sub-bg` | `#1f2d3d` | 二级菜单 / 当前项底色 |
| `--sidebar-logo-bg` | `#2b2f3a` | Logo 区 |
| `--sidebar-text` | `#bfcbd9` | 侧栏普通文字 |
| `--sidebar-active` | `#409eff` | 当前菜单高亮 |
| `--success` / `--warning` / `--danger` / `--info` | `#67c23a` / `#e6a23c` / `#f56c6c` / `#909399` | 语义色，只表达语义 |
| `--bg-page` | `#f0f2f5` | 页面底色 |
| `--bg-card` | `#ffffff` | 卡片 / 表格 / 输入框 |
| `--fill-light` | `#f5f7fa` | 表头、浅填充、查询区 |
| `--border` / `--border-light` | `#dcdfe6` / `#ebeef5` | 边框 / 分割线 |
| `--text-1` / `--text-2` / `--text-3` / `--text-4` | `#303133` / `#606266` / `#909399` / `#c0c4cc` | 主文 / 正文 / 次文 / 占位 |

### 3.2 字号、间距、圆角、尺寸

| 类别 | 令牌 | 值 |
|------|------|----|
| 字体 | `--font-sans` | `"PingFang SC","Microsoft YaHei",system-ui,...` |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-small` / `--fs-caption` | 20 / 16 / 14 / 13 / 12 px |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32 px |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | 2 / 4 / 8 px（不超过 8px） |
| 阴影 | `--shadow-card` / `--shadow-pop` | 卡片优先边框；弹层柔和阴影 |
| 顶栏 | `--header-h` | 60 px |
| 侧栏 | `--sidebar-w` / `--sidebar-w-collapsed` | 230 / 64 px |
| 表格 | `--table-pad-v` / `--table-pad-h` | 12 / 18 px |
| 主按钮 | Element `el-button--primary` | 高度 32（small）/ 28（mini），圆角 4px |

### 3.3 暗色

`html.theme-dark` 覆盖上述令牌，并补充 Element 组件的深色规则（卡片、输入、表头、标签、默认按钮）。暗色为**预览能力**，实现时按项目需要开启，不强制。

---

## 4. 九屏说明

| 屏幕 | 锚点 | 覆盖编号 | 内容要点 | MVC 边界 |
|------|------|----------|----------|----------|
| 登录与账号 | `#screen-login` | A-01、A-02、A-07、A-08、J-01 | 左品牌 + 右登录卡；用户名/密码/验证码位/记住我/注册/第三方/语言；6 张能力状态卡 | 密码 + 注册 Tab + 已绑定 OAuth；验证码为保留位；短信/邮箱、MFA、找回、激活、回跳注册标 API 专属 |
| 壳层与导航 | `#screen-shell` | B-01~B-04、B-06、B-07、B-09、J-02 | 深色侧栏多级菜单、折叠、面包屑、菜单搜索、租户、语言、铃铛、用户下拉；5 个状态小卡 | 无多标签；菜单来自 `ManageProvider.Menu`；租户切换 `GET /Admin?TenantId=` |
| 列表页 | `#screen-list` | C-01~C-11、J-02、J-04 | 工具栏 + 批量条 + 8 类查询（可折叠）+ 全 ItemType 表格 + 统计行 + 分页 + 空/加载/错误 + 危险确认 | 服务端分页；导入导出走现有 Action；“图表视图切换”不实现（MVC 图表用上下区域） |
| 表单与详情 | `#screen-form` | D-01~D-06、J-02 | 3 组卡片 + 三列栅格 + 全部控件 + 必填/说明/错误 + 未保存确认 + 底部操作栏 + 只读详情 | 独立 Razor 页；附件随表单 multipart；大字段全宽；字段元数据来自实体 |
| 工作台 | `#screen-workbench` | E-01、E-02 | 欢迎横幅 + 6 KPI + 趋势图 + 角色分布 + 快捷入口 + 最近登录 + 系统/个人信息 + 卡片三能力 | WidgetManager 按角色过滤；布局保存到 Parameter 表；不实现 SPA 卡片拖拽的复杂动画，保留拖动/隐藏/重置 |
| 通知 | `#screen-notify` | F-01~F-03 | 分类 + 消息列表 + 未读/已读 + 全部已读 + 偏好 + 实时连接状态 | 站内信轮询；SSE 实时流标 API 专属；铃铛复用 `_NotifyBell.cshtml` |
| 个人中心与安全 | `#screen-account` | G-01~G-03 | 资料卡 + 基本资料表单 + 安全设置（改密/绑定/第三方/MFA/关闭）+ 登录记录 | 资料/改密/绑定已实现；MFA 与关闭账号标 API 专属 |
| 系统管理 | `#screen-admin` | H-01~H-07 | 角色权限树、用户角色分配、设置中心 Tabs、文件管理、无 meta 降级 | 权限树复用 `Menu.Root.AllChilds`；配置页为独立控制器；文件管理按 `EnableFileManager` 显隐 |
| 状态页 | `#screen-status` | B-08、J-02、J-03 | 403 / 404 / 500 / 加载中 + 401/429 约定 + traceId | 保留导航与可达操作；不白屏、不泄露资源详情 |

### 4.1 列表页 ItemType 覆盖

设计稿表格实际渲染：布尔（开关 + 彩色文字）、枚举（标签）、Map/数据源（链接）、树形部门、手机脱敏、地区路径、金额、整数千分位、百分比（进度条 + 彩色）、时长、日期、日期时间、IP（悬浮归属地）、标签、大文本省略、Markdown 只读、Json 折叠标记、颜色色块、图标、附件下载、超链接、虚拟列（彩色文字/行底色）、统计行、操作列。

### 4.2 表单控件覆盖

文本、密码（不回显）、大文本、布尔开关、整数/金额、百分比、日期、日期时间、下拉单选、多选标签、树选择、地区级联、时长（时/分/秒）、图片上传预览、文件上传（拖拽 + 进度）、富文本、Markdown（编辑 + 预览）、Json（校验提示）、颜色选择器、图标选择器、LOV、Map 下拉、只读字段。

### 4.3 响应式

- `>1280px`：列表查询 4 列、表单 3 列、工作台 6 KPI。
- `≤1200px`：查询 3 列；`≤992px`：侧栏收为抽屉，表单单列，表格横向滚动，工具栏按钮文字收敛，通知/账户/系统管理单列。
- `390px` 画布模拟：同 `≤992px` 规则，侧栏抽屉、查询单列、KPI 2 列、表单单列。

### 4.4 无障碍与安全

- 图标按钮带 `aria-label`，菜单/标签/树节点使用 `role` + `aria-selected/expanded`，键盘 Enter/Space 可触发。
- 全局 `:focus-visible` 焦点环。
- 危险操作均有二次确认样式；删除全部要求输入“删除”并依赖后端二次拒绝。
- Markdown/富文本注释声明“XSS 清理、不执行脚本”。

---

## 5. 落地映射（真实视图与端点）

> 迁移/实施时按“屏幕 → 视图 → 端点”逐项对照；**不新增接口**。

| 屏幕 | 现有/目标视图（`NewLife.Cube.ElementUI` 或 `NewLife.CubeNC/Views`） | 端点（现有） | 备注 |
|------|--------------------------------------------------------------------|--------------|------|
| 登录 | `Areas/Admin/Views/User_ElementUI/Login.cshtml`；注册 Tab 复用 `_Login_Register.cshtml` | `GET/POST /Admin/User/Login`、`GET /Admin/User/GetLoginKey`、`POST /Admin/User/Register`、`GET /Admin/User/Logout`、`/Sso/Login?name={name}` | 登录页无独立注册 GET 路由，注册是 Tab |
| 壳层 | `Views/ElementUI/CubeIndex.cshtml`、`_Left.cshtml`、`_Layout_Nav.cshtml`、`_MenuSearch.cshtml`、`_NotifyBell.cshtml` | `GET /Admin`、`?action=site`、`?action=userinfo`、`GET /Admin?TenantId={id}`、`/Admin/NotificationRecord/Notify*` | 菜单由后端过滤；`EnableMenuSearch` 控制搜索 |
| 列表 | `Views/ElementUI/List.cshtml`、`_List_Toolbar.cshtml`、`_List_Toolbar_Adv.cshtml`、`_List_Toolbar_Batch.cshtml`、`_List_Data.cshtml`、`_List_Pager.cshtml`、`_List_Search.cshtml`、`_DateRange.cshtml`、`_Enable.cshtml` | `GET /Admin/{Entity}`；`Add/Edit/Delete/DeleteSelect/DeleteAll`；`ExportExcel/ExportCsv/ExportXml/ExportJson`；`POST ImportFile`；`Develop?act=Backup|Restore|Clear` | 导入自动识别 xlsx/csv/json/zip；导出中文/英文表头 |
| 表单 | `Views/ElementUI/ObjectForm.cshtml`、`_Form_String/_Form_Boolean/_Form_DropDownList/_Form_ListBox`；目标补齐 `_Form_DateTime/_Form_Int/_Form_Decimal/_Form_Image/_Form_File/_Form_Html/_Form_Markdown/_Form_Map/_Form_Group` | `GET /Admin/{Entity}/Add|Edit/{id}`、`POST Add|Edit` | 附件随表单 multipart（`{field}_attachment`），无独立上传端点 |
| 工作台 | `NewLife.CubeNC/Areas/Admin/Views/Index/Dashboard.cshtml`（WidgetManager）；目标新增 `Index_ElementUI/Dashboard.cshtml` | `GET /Admin/Index/Dashboard`、`GET /Admin/Index/MonitorData`、`POST SaveOrder`、`HideWidget`、`ResetLayout` | 现有 Dashboard 为通用视图，Element 皮肤需补专属视图 |
| 通知 | `Views/Shared/_NotifyBell.cshtml`；消息中心复用通用列表视图；目标补 `Views/ElementUI` 版列表 | `NotifyCount`、`NotifyRecent`、`NotifyMarkRead`、`NotifyMarkAllRead`、`GET /Admin/NotificationRecord?channel=InApp` | SSE 为 API 版专属 |
| 个人中心 | `Areas/Admin/Views/User_ElementUI/Info.cshtml`；`User/ChangePassword.cshtml`、`User/Binds.cshtml` | `GET/POST /Admin/User/Info`、`ChangePassword`、`Binds`、`TenantSetting` | MFA/关闭账号为 API 版专属 |
| 系统管理 | `Areas/Admin/Views/Role/SetPermission.cshtml`、`User_ElementUI/Info.cshtml`、`Views/ElementUI/ObjectForm.cshtml`、`File/Index.cshtml`、`Views/Shared/NoPermission.cshtml` | `POST /Admin/Role/Edit/{id}`；`POST /Admin/User/Info/{id}`；`/Admin/Core|Sys|XCode|Cube|OAuthConfig`；`/Admin/File/{Upload|Delete|Compress|Decompress|Download|Copy|Paste|Move}` | 权限树按租户角色过滤；文件管理按 `EnableFileManager` 显示 |
| 状态页 | `Views/Shared/NoPermission.cshtml`、`Error.cshtml` | 401 → `/Admin/User/Login?r=...`；403/404/429/500 由框架中间件返回 | 保留导航；错误页显示 traceId |

### 5.1 实施差距（诚实记录）

1. **表单类型不齐**：ElementUI 皮肤目前只覆盖字符串、布尔、下拉、多选；日期、数值、地区、上传、富文本、Markdown、Json、颜色、图标等仍会落到共享 Bootstrap 风格局部视图，视觉不一致。实施时按设计稿补齐 Element 版 `_Form_*`。
2. **工作台无专属视图**：现有 `Dashboard.cshtml` 为通用视图，需新增 `Index_ElementUI/Dashboard.cshtml` 才能达到设计稿的 KPI/图表/快捷入口布局。
3. **通知中心、文件管理、权限树**：复用共享视图，样式与 Element UI 不一致；需按本稿补皮肤版视图或局部样式。
4. **登录验证码**：后端无端点，设计稿标注保留位；实施时先隐藏，待后端补齐再启用。
5. **暗色**：仅设计稿预览；落地时按 CSS 变量覆盖，不改变业务结构。

---

## 6. 迁移与风险

### 6.1 Element UI → Element Plus 对照（只列本稿用到的）

| 主题 | Element UI 2.15 | Element Plus 2.x | 迁移动作 |
|------|------------------|-------------------|----------|
| 框架 | Vue 2.7 | Vue 3.4+ | `v-model` 语义、`slot-scope`、`$listeners`、filters 全部调整 |
| 菜单 | `el-menu` 的 `background-color/text-color/active-text-color` 属性 | 属性移除，改用 CSS 变量 `--el-menu-bg-color` 等 | 把设计令牌映射到 EP CSS 变量 |
| 表格 | `el-table` + `slot-scope="scope"`；`size="mini"` | `#default="scope"`；`size="small"`（mini 移除） | 模板语法与尺寸替换；`row-class-name`、`show-overflow-tooltip` 不变 |
| 分页 | `:current-page.sync` | `v-model:current-page` | `.sync` 全部改成 `v-model:*` |
| 表单 | `el-form` / `el-form-item` / `rules` | 基本一致；`slot="label"` → `#label` | 校验回调、`fieldErrors` 映射不变 |
| 上传 | `el-upload` + `slot="tip"` / `slot="file"`；`file-list` | `#tip` / `#file`；`v-model:file-list` | 上传地址、`before-upload`、`http-request` 不变 |
| 对话框 | `el-dialog :visible.sync` | `v-model` | 若保留弹窗需改 |
| 按钮 | `type="text"` | `link` 或 `text`（新版） | 文本按钮替换 |
| 标签 | `size="mini"` | `size="small"` | 尺寸统一 |
| 开关 | `active-color` / `inactive-color` | 改为 CSS 变量 / 新属性 | 颜色走令牌 |
| 图标 | `el-icon-*` 字体类 | `@element-plus/icons-vue` 组件 | 建立 `ICON_MAP`：Element Plus 名称 ↔ EP 组件 ↔ FA 兜底 |
| 消息/确认 | `$message`、`$confirm` | 基本一致 | 引入方式改为按需导入 |

### 6.2 迁移后保持不变的结构

- 9 屏信息架构与字段分组不变。
- 侧栏 230/64、顶栏 60、表格 12/18、圆角 4、主色 #409eff 不变。
- 权限位（0x01/0x02/0x04/0x08/0x10/0x20）与按钮显隐规则不变。
- 列表列顺序、表单字段顺序、查询条件分组不变。
- 端点与后端契约不变（仍由 Razor 控制器/实体元数据驱动）。
- 状态页与危险确认文案不变。

### 6.3 风险与应对

| 风险 | 影响 | 应对 |
|------|------|------|
| Vue 2/Element UI 无安全补丁 | 长期安全风险 | 尽快排期迁移；期间收敛第三方脚本、开启 CSP、限制上传类型 |
| 图标字体在 EP 不可用 | 迁移后图标丢失 | 设计稿注释已存 Element Plus 名称；建立映射表与回退图标 |
| Element 私有样式覆盖 | 迁移后视觉漂移 | 只依赖令牌与标准类名；不深度覆写组件内部 DOM |
| 共享 Bootstrap 局部视图混用 | 视觉不一致 | 按 §5.1 补齐 Element 版 `_Form_*`、Dashboard、文件/权限视图 |
| 旧浏览器/新浏览器差异 | 布局或脚本失效 | 以 Edge/Chrome 最新版为基线；不承诺 IE |

---

## 7. 验收清单

### 7.1 设计稿自检（本次已完成）

- [x] 单文件、`lang="zh-CN"`、meta description、标题“ElementUI 皮肤设计稿 - 魔方”。
- [x] 9 个 `<section class="screen" id="screen-*">`，`<section>` 开闭数量一致。
- [x] `:root` 令牌逐项注释：主色、侧栏、语义色、圆角、间距、字号、表格内边距。
- [x] 顶部固定工具条：9 屏按钮 + 1440/2560/390 宽度模拟 + 暗色开关，切屏同步 `location.hash`。
- [x] 登录屏：品牌区 + 登录卡 + 密码/验证码/第三方/语言 + 注册/找回/激活/MFA 状态卡（标注 MVC/API）。
- [x] 壳层：深色侧栏多级菜单 + 折叠 + 面包屑 + 菜单搜索 + 用户下拉 + 铃铛下拉 + 租户切换。
- [x] 列表：工具栏 + 批量条 + 8 类查询控件 + 折叠/重置 + 全 ItemType 表格 + 统计行 + 分页 + 空/加载/错误 + 危险确认。
- [x] 表单：分组卡片 + 三列栅格 + 全部控件（级联/时长/上传/富文本/Markdown/Json/颜色/图标/密码/LOV/多选/树选择）+ 必填/说明/错误 + 未保存确认 + 底部操作栏 + 只读详情。
- [x] 工作台：KPI + 两台 ECharts + 快捷入口 + 最近登录 + 系统/个人信息 + 卡片三能力提示。
- [x] 通知、个人中心与安全、系统管理（权限树/角色分配/设置 Tabs/文件管理/无 meta 降级）、状态页。
- [x] 真实中文数据，无占位文本、无 `{{}}` 占位。
- [x] 响应式：≤992px 抽屉侧栏、表单单列、表格横滚；390 画布模拟。
- [x] 无障碍：图标按钮 `aria-label`、`role`/`aria-*`、`:focus-visible`、键盘触发。
- [x] 端点来自现有控制器，未新增接口；未知能力明确标注“API 版专属”。
- [x] 浏览器实测：登录、壳层、列表、表单、工作台（图表渲染）、通知、个人中心、系统管理、状态页均正常渲染；控制台无本页脚本错误。

### 7.2 实施验收（后续按功能清单）

- [ ] 按 `皮肤功能清单` P0 逐项落地，P0 未清零不发布。
- [ ] 列表/表单每种 ItemType 有实际渲染与边界数据。
- [ ] 查询区控件判定顺序：`lovCode`/`dataSource` 优先于数值类型。
- [ ] 导入/导出 Excel、Csv、Json、Xml、Zip；Zip 导入实测。
- [ ] 删除选中/删除全部/清空表二次确认与后端拒绝路径。
- [ ] 表单 `code=-2` + `fieldErrors` 定位、未保存离开确认。
- [ ] 工作台布局保存/隐藏/重置跨会话生效。
- [ ] 通知未读数轮询、全部已读、偏好保存。
- [ ] 权限树保存后菜单即时生效；租户切换刷新菜单与数据。
- [ ] 401/403/404/429/500 与加载态、空态、重试。
- [ ] 2K/4K/平板/手机窄屏不破版；暗色（若启用）对比度达标。
- [ ] 多语言：界面文案走词表，实体/字段/枚举由后端下发。

---

（完）
