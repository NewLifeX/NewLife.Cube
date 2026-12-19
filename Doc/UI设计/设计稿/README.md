# 魔方皮肤 HTML 设计稿（基线约定 + 索引）

> 版本：v1.0 | 日期：2026-12-03
>
> 本目录存放各皮肤的可交互 HTML 设计稿。**设计稿即规格**：后续按设计稿逐项实现《[皮肤功能清单](../皮肤功能清单.md)》中的功能，设计稿中的结构、字段、状态与交互可直接映射到皮肤代码。
> 设计理念与条款依据：《[皮肤设计规范](../皮肤设计规范.md)》；功能编号与等级依据：《[皮肤功能清单](../皮肤功能清单.md)》；各皮肤现状依据：《[皮肤完成度对比报告](../皮肤完成度对比报告.md)》《[皮肤现状审计](../皮肤现状审计.md)》。

## 1. 皮肤索引

| 皮肤 | 技术栈（设计稿采用的最新稳定版） | 设计稿 | 设计说明 | 视觉方向 |
|------|-------------------------------|--------|----------|----------|
| Vue（官方 SPA） | Vue 3.5 + Element Plus 2.14 + Tailwind 4 + ECharts 6 | [Vue-设计稿.html](Vue/Vue-设计稿.html) | [Vue-设计说明.md](Vue/Vue-设计说明.md) | 单 HTML 完整设计稿 · 六套气质（清岚/晴川/松墨/暮山/玄素/茶珀）× 浅深 · 表单抽屉/弹窗全局可选；待选默认主题与人工确认 |
| AdminLTE | AdminLTE 4.10 + Bootstrap 5.3 + FontAwesome 6 | [AdminLTE-设计稿.html](AdminLTE/AdminLTE-设计稿.html) | [AdminLTE-设计说明.md](AdminLTE/AdminLTE-设计说明.md) | 经典蓝白、card-outline、small-box |
| ElementUI（MVC） | Vue 2.7 + Element UI 2.15（终版，已停止维护） | [ElementUI-设计稿.html](ElementUI/ElementUI-设计稿.html) | [ElementUI-设计说明.md](ElementUI/ElementUI-设计说明.md) | 深色侧栏 + Element 蓝，降低迁移成本 |
| LayuiAdmin | Layui 2.13（含暗色主题模块） | [LayuiAdmin-设计稿.html](LayuiAdmin/LayuiAdmin-设计稿.html) | [LayuiAdmin-设计说明.md](LayuiAdmin/LayuiAdmin-设计说明.md) | 简约轻盈、38px 行高、描边按钮 |
| Metronic | Metronic 8 视觉语言（Bootstrap 5.3） | [Metronic-设计稿.html](Metronic/Metronic-设计稿.html) | [Metronic-设计说明.md](Metronic/Metronic-设计说明.md) | 浅色侧栏 + 紫色主色，Metronic 8 Demo 7 风 |
| Metronic8 | Metronic 8（Bootstrap 5.3） | [Metronic8-设计稿.html](Metronic8/Metronic8-设计稿.html) | [Metronic8-设计说明.md](Metronic8/Metronic8-设计说明.md) | 深色侧栏 + `#009ef7`，Metronic 8 Demo 1 风 |
| Tabler | Tabler 1.8.1 + Bootstrap 5.3 | [Tabler-设计稿.html](Tabler/Tabler-设计稿.html) | [Tabler-设计说明.md](Tabler/Tabler-设计说明.md) | 紧凑密度、细边框、`ti` 图标；已内置 Core（侧栏 + 顶栏 combined） |
| Blazor | .NET 10 Blazor + BootstrapBlazor 11 + Bootstrap 5.3 | [Blazor-设计稿.html](Blazor/Blazor-设计稿.html) | [Blazor-设计说明.md](Blazor/Blazor-设计说明.md) | BootstrapBlazor 组件语义、浅色侧栏 |
| ACE（MVC 默认皮肤） | Bootstrap 3.4.1 + ACE 主题 + FontAwesome 4.7；iframe 多标签 | [ACE-补充设计稿.html](ACE/ACE-补充设计稿.html) | [ACE-补充设计说明.md](ACE/ACE-补充设计说明.md) | 深蓝顶栏 + 经典 ACE 蓝 |

> ACE 的登录、列表、表单、工作台、用户信息已有专项设计稿：[登录页-MVC版](../登录页-MVC版.html)、[列表页](../ACE-列表页.html)、[表单页](../ACE-表单页.html)、[工作台](../工作台.html)、[用户信息](../用户信息.html)、[设计说明](../ACE-设计说明.md)；本次补充稿覆盖壳层与导航、通知、个人中心与安全、系统管理、状态页 5 屏，并在壳层屏加入 iframe 多标签（`CubeSetting.EnableTabs` 默认开启）。API 版登录参考：[登录页-API版](../登录页-API版.html)、[工作台设计说明](../工作台设计说明.md)。

### 1.2 MVC 内置皮肤依赖版本（2026-12-04 升级）

| 皮肤 | 升级前 | 升级后 | 上游状态与依据 |
|------|--------|--------|----------------|
| ACE | Bootstrap 3.3.7 + ACE 主题 | **Bootstrap 3.4.1** + ACE 主题（不变） | ACE 主题上游 `bopoda/ace` 已于 2020-04 停止更新并归档（GitHub archived=true，无 releases/tags），**不存在可升级的新版本**；Bootstrap 3.4.1 是 3.x 最后一个正式版（安全修复 + bug 修复，API 与 3.3.7 一致） |
| layui | layui 2.6.8 | **layui 2.13.9** | layui 官方最新正式版（GitHub `layui/layui` 最新 release v2.13.9）；2.8 起模块全部内置于 `layui.js`，自定义模块需 `layui.extend` 显式映射路径 |
| Tabler | Tabler 1.8.1 | Tabler 1.8.1（无需升级） | `tabler/tabler` 最新 release `@tabler/core@1.8.1`（2026-12-03 发布），当前已是全系列最新 |

**升级原则**：只升到"同代最后一个正式版"或"官方最新正式版"，不跨大版本重写皮肤；ACE 停在 Bootstrap 3.x 是因为 ACE 主题与全部共享视图（`Views/Shared`）都基于 BS3 的类名与栅格，跨到 BS4/5 等于重写皮肤，违背"99% 场景功能不变"的前提。

### 1.1 外部仓库皮肤（第三代 SPA，各自仓库维护）

以下皮肤已迁出本仓库，设计稿与说明存放在各自仓库的 `Doc/UI设计/设计稿/{皮肤}/`，与本目录使用同一套九屏基线与功能编号。
**2026-12-04 起，下列 10 个仓库的前端依赖已统一升级到最新稳定版**，设计稿 CDN 与设计说明已同步。

| 皮肤 | 仓库 | 升级后技术栈 | 设计稿（仓库内相对路径） |
|------|------|-------------|--------------------------|
| React | `NewLife.Cube.React` | React 19.3 + antd 6.7 + Vite 8.4 + zustand 5 | `Doc/UI设计/设计稿/React/React-设计稿.html` |
| Angular | `NewLife.Cube.Angular` | Angular 22.3 + ng-zorro 22.2 + TypeScript 6.0 | `Doc/UI设计/设计稿/Angular/Angular-设计稿.html` |
| MUI | `NewLife.Cube.MUI` | React 19.3 + MUI 9.6 + Emotion 11.14 + Vite 8.4 | `Doc/UI设计/设计稿/MUI/MUI-设计稿.html` |
| NaiveUI | `NewLife.Cube.NaiveUI` | Vue 3.5 + naive-ui 2.45 + vue-router 5.6 + pinia 4.1 | `Doc/UI设计/设计稿/NaiveUI/NaiveUI-设计稿.html` |
| Vuetify | `NewLife.Cube.Vuetify` | Vue 3.5 + Vuetify 4.3 + vue-router 5.6 + pinia 4.1 | `Doc/UI设计/设计稿/Vuetify/Vuetify-设计稿.html` |
| ArcoVue | `NewLife.Cube.ArcoVue` | Vue 3.5 + Arco 2.59 + vue-router 5.6 + pinia 4.1 | `Doc/UI设计/设计稿/ArcoVue/ArcoVue-设计稿.html` |
| TDesign | `NewLife.Cube.TDesign` | Vue 3.5 + TDesign 1.21 + vue-router 5.6 + pinia 4.1 | `Doc/UI设计/设计稿/TDesign/TDesign-设计稿.html` |
| Shadcn | `NewLife.Cube.Shadcn` | React 19.3 + Tailwind 4.3 + Radix + TanStack Table 9.3 | `Doc/UI设计/设计稿/Shadcn/Shadcn-设计稿.html` |
| Svelte | `NewLife.Cube.Svelte` | Svelte 5.60 + SvelteKit 3.4 + Tailwind 4.3 + Vite 8.4 | `Doc/UI设计/设计稿/Svelte/Svelte-设计稿.html` |
| Soybean | `NewLife.Cube.Soybean` | Vue 3.5 + Element Plus 2.14 + Soybean Admin + UnoCSS 66 | `Doc/UI设计/设计稿/Soybean/Soybean-设计稿.html` |

> 全系列统一：Vite 8.4、ECharts 6.1（Svelte/Angular/MUI/Shadcn/Vue 系）、Vue 系 vue-router 5.6 + pinia 4.1 + vue-tsc 3.3。
> TypeScript 未升 7.x：Angular 22 要求 `>=6.0 <6.1`，Vue 系保持 5.9 以匹配 vue-tsc/eslint，属于框架兼容约束而非遗漏。
> 升级验证：各仓库 `pnpm build` 全部通过，并有单测的仓库全部通过（React 539、Angular 70、MUI 74、NaiveUI 110、Vuetify 124、ArcoVue 110、TDesign 104、Shadcn 19、Svelte 55、Soybean 32）。

## 2. 每份设计稿的结构

单文件、可离线双击预览（CDN 资源需联网）。顶部固定一条**设计稿工具条**（不属于最终 UI）：

- 屏幕切换：登录与账号 / 壳层与导航 / 列表页 / 表单与详情 / 工作台 / 通知 / 个人中心与安全 / 系统管理 / 状态页
- 主题切换（支持暗色的皮肤）、视图宽度提示（常规 / 2K / 手机）
- 右上角显示本设计稿覆盖的功能编号汇总

每屏结构约定：

```
<section class="screen" id="screen-login">   ← 一屏一个 section，满宽
  <div class="spec-bar">A-01 · A-02 · A-03 …</div>  ← 本屏覆盖的功能编号
  … 页面内容（真实中文数据，不用占位符）
</section>
```

HTML 注释中标注实现映射，例如：

```html
<!-- [C-05] 工具栏：新增/导入/导出/刷新/图表/列设置/高级；按钮按权限显隐，无权限不渲染 -->
```

## 3. 设计令牌（Design Tokens）

每份设计稿在 `:root` 定义自身令牌，并注释用途；实现时迁移为皮肤样式表变量。

| 类别 | 令牌 | 取值建议 |
|------|------|----------|
| 字体 | `--font-sans` | 系统字体栈：`"PingFang SC", "Microsoft YaHei", system-ui, sans-serif` |
| 字号 | `--fs-page-title` / `--fs-card-title` / `--fs-body` / `--fs-caption` | 20 / 16 / 14 / 12 px |
| 间距 | `--sp-1` ~ `--sp-6` | 4 / 8 / 12 / 16 / 24 / 32 px |
| 圆角 | `--radius-sm` / `--radius` / `--radius-lg` | 4 / 8 / 12 px（不超过 12px） |
| 阴影 | `--shadow-card` / `--shadow-pop` | 卡片用边框优先；弹层柔和阴影 |
| 主色 | `--brand` | 各皮肤自身主色（见索引表） |
| 语义色 | `--success` / `--warning` / `--danger` / `--info` | 仅表达对应语义 |
| 中性色 | `--bg-page` / `--bg-card` / `--border` / `--text-1` / `--text-2` / `--text-3` | 背景 / 卡片 / 边框 / 主文 / 次文 / 弱文 |

## 4. 屏幕清单与功能映射

| 屏幕 | 锚点 | 覆盖功能（《皮肤功能清单》编号） |
|------|------|----------------------------------|
| 登录与账号 | `#screen-login` | A-01 ~ A-08、J-01 |
| 壳层与导航 | `#screen-shell` | B-01 ~ B-09、J-02 |
| 列表页 | `#screen-list` | C-01 ~ C-11、J-02、J-04 |
| 表单与详情 | `#screen-form` | D-01 ~ D-06、J-02 |
| 工作台 | `#screen-workbench` | E-01、E-02 |
| 通知 | `#screen-notify` | F-01 ~ F-03 |
| 个人中心与安全 | `#screen-account` | G-01 ~ G-03 |
| 系统管理 | `#screen-admin` | H-01 ~ H-07 |
| 状态页 | `#screen-status` | B-08、J-02、J-03 |

## 5. 通用设计要求（所有皮肤）

1. **真实数据**：中文业务数据（用户、角色、菜单、订单、日志、租户），禁止 lorem ipsum、`{{}}` 占位。
2. **状态完整**：每个数据区域同时给出正常态与 加载 / 空态 / 错误 的示意（可用同屏小卡或状态页展示）。
3. **字段类型全覆盖**：列表与表单至少各覆盖 布尔、枚举、数据源/Map、日期时间、数值/金额/百分比、时长、图片/文件、大文本省略、富文本/Markdown、Json、颜色/图标、地区级联、LOV。
4. **权限可见性**：按钮旁用徽标或注释说明权限位（详情 0x01 / 新增 0x02 / 修改 0x04 / 删除 0x08 / 审批 0x10 / 导出 0x20）。
5. **危险操作**：删除、批量删除、删除全部、清空表、关闭账号必须二次确认样式。
6. **响应式**：≤992px 侧栏收起为抽屉，查询区折叠，表单单列，表格横向滚动，操作列收敛为图标或“更多”。
7. **无障碍**：图标按钮带 `aria-label` 或 tooltip；焦点态可见；文本对比度足够。
8. **深度链接**：工具条屏幕切换同步 `location.hash`，方便后续按屏实现与评审。
9. **不发明接口**：涉及接口的位置在注释中写现有端点（如 `GET /Cube/MenuTree`、`GET /api/Admin/Index/Dashboard`、`POST /Notify/*`），不虚构新接口。
10. **多语言**：界面文案中文，注释标注“文案走词表”；实体名/字段名/列头/枚举由后端按语言下发。

## 6. 后续实现流程

1. 按屏幕评审设计稿（一屏一屏确认）。
2. 在皮肤代码中按 `功能编号` 逐项落地，复用 `@newlifex/cube`（SPA）或现有 Razor 局部视图（MVC）。
3. 每项完成后在皮肤的功能自查表记录编号、状态与证据（对应《皮肤功能清单》§7）。
4. 设计稿与实现不一致时，先改设计稿再改代码，避免规格漂移。
