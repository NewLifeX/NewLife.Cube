# CubeTable

魔方默认列表页的**单一集成组件**：一个组件就是一个列表页。v2.7 列表工作区骨架为
**可选的大卡片概览 → 一张列表工作区卡片（搜索条 → 表格工具栏（操作 + 指标 + 视图控制）→ 表格 → 分页）**，
最大宽度 1530px。结构与视觉对齐 SmartMES 前端的 `src/components/ListPage`（MES 全站 62 个列表页用的就是它）。定制一律走具名插槽。

当前状态：**默认列表页的唯一实现**。默认不渲染可见标题、眉题、说明行与页头总数/导入入口；页面身份只保留隐藏的读屏 `h1`，
工具栏只在有页面说明文案时显示「页面说明」入口。内嵌列表不生成独立页头、页面说明入口与概览折叠开关。

---

## 列表工作区结构

| 段 | 组件 | 类名 | 说明 |
| --- | --- | --- | --- |
| ⓪ 页面身份（语义） | `#header` 兼容包装 / 读屏 `h1` | `.ct-sr-title` | 不可见，只给读屏；可见位置由多标签、侧栏、面包屑承担；页面说明由工具栏入口提供（有说明才显示） |
| ⓪′ 大卡片概览（可选） | 页面经 `#header-extra` / `#below-table` 传入 | `.ct-overview` / `.ct-below` | 按页折叠、默认展开、浏览器本地记忆；收起后只留工具栏「展开概览」，不隐藏筛选与操作 |
| ① 搜索条件 | `CubeTableSearch` | `.cts-wrap` | 默认一行固定关键字 + 单个日期区间（只到天；其余条件收进「更多」）；展开后条件网格，底部左侧收起、右侧重置/查询，查询后保持展开；收起时「更多」显示已生效隐藏条件数；支持即时筛选语义 |
| ② 表格工具栏 | `CubeTableToolbar` | `.ctt` | 左起新增 → 批量/业务 → 内联指标；右侧图表 → 页面说明 → 刷新 → 列设置 → 高级；勾选后批量替换指标 |
| ③ 表格 | `CubeTableGrid` | `.ct-table-wrap` | `.table-wrap` + `el-table height=100%` |
| ④ 分页 | `CubeTablePagination` | `.ctp` | 左「共 N 条」（全页唯一总数，数字加粗、千分位），右分页器 + 每页条数下拉 |

原「操作栏 + 指标行」已合并进 `.ctt`，表格因此上移一层。`CubeTableActions` 与
`CubeTableMetrics` 仍单独导出，供业务页独立使用。`core/views/index.vue` 通过 `#header`（兼容页头）、
`#header-extra`、`#inline-cards`、`#toolbar-extra`、`#below-table` 把页面可视化声明放到对应位置。

列表页**不参与全局专注操作**（不读取、不切换、不写入会话级专注状态）；工作台保留自己的专注模式。
列表只按页面折叠大卡片概览（默认展开、浏览器本地记忆，收起后仅工具栏保留展开入口，不隐藏筛选、操作与内联指标）。

> 设置中心不是列表页：页面本身不加关键字或日期搜索，也不在面板上方另摆可见页头。表单型设置的保存/恢复、保存状态与页面说明问号入口位于设置面板标题行；列表型设置项内嵌 `CubeTable` 时传 `pageIdentity=false`，不生成独立页头、页面说明入口与概览折叠开关，也没有保存操作。

### 滚动模型：视口自适应，只有表格内滚动

`.cube-table` 高 100%、宽 100%、最大宽度 1530px 并居中；页面本身不出纵向滚动条，只有表格数据区滚动
（工具栏/表格/分页包在一张 `.ct-panel` 列表工作区卡片里，表格区 `flex:1 + min-height:0`；`el-table height=100%`；
补充概览挂表格下方时容器可纵向滚动）。搜索条 `flex-shrink:0`，展开时变高、表格区自动变矮，收起时反之——
**筛选展开/收起天然自适应，无需额外代码**。

> **宿主契约（必读，否则分页会被顶出视窗、整页滚动）**：`height:100%` 依赖祖先链给出**确定高度**。
> 宿主内容区必须 `height:100vh; overflow:hidden`（框架自带 `TopMenu` 布局即 `calc(100vh - 页头)`），
> 仅 `min-height:100vh` 不算确定高度，百分比高度不生效→表格按内容撑高。`CubeTable` 自身已加
> `overflow:hidden` 兜底，但撑不满的根因仍在宿主高度链。

---

## 高级菜单与批量条

工具栏表面常驻 `新增`、业务按钮与内联指标；导入、导出、删除和开发工具统一收进工具栏右侧的「高级」下拉，按「导出 → 导入 → 删除 → 开发工具」分组。高级菜单是列表页导入导出的**唯一默认入口**，页头和工具栏默认不再另摆常驻导入、导出按钮（高级菜单关闭时的唯一导入备用入口见下），与 ACE 等皮肤的操作收纳方式一致：

- **导出**（最常用，`exportFormat` 指定格式排第一，默认 Excel）：导出 Excel / Csv / Json / Xml / Zip
- **导入**（未只读 + 新增权限；`importAccept` 控制可选文件类型）：导入数据
- **删除**（删除权限）：删除选中（勾选后出现，带条数）/ 删除全部（当前查询结果，无查询条件时置灰）
- **开发工具**（`/meta` 的 `develop && isSystem`）：备份到服务器 / 备份并下载 / 从最新备份恢复 / 清空数据表（仅无查询条件）

`showAdvanced=false` 时整个高级菜单不显示：导出、删除全部与开发工具入口一并收起；导入若仍开启，工具栏保留**唯一一个导入备用入口**，不恢复页头导入，也不另设常驻导出口。

批量启用/禁用/删除只在勾选后以 `CubeTableBatchBar` 出现，不勾选时不占位；勾选后批量条替换内联指标与普通指标，不叠第二行。批量条内动作用链接样式降低视觉重量；
动作请求进行中只保留当前动作可点（展示 loading），其它动作与「取消选择」一并置灰。业务自定义
`meta.toolbar` 按钮仍平铺在操作区，不进入高级菜单。

---

## 最小用法

```vue
<!-- 默认列表页：按当前路由推导实体，拉 meta 元数据，渲染完整 CRUD -->
<template>
  <CubeTable />
</template>

<script setup lang="ts">
import { CubeTable } from '@newlifex/cube-vue/core/components/CubeTable';
</script>
```

```vue
<!-- 嵌入 / 自管引擎：自己建上下文，一个组件挂两张表也互不干扰 -->
<template>
  <CubeTable :context="alarm" />
  <CubeTable :context="history" />
</template>

<script setup lang="ts">
const alarm = useCubeEngine({ apiPrefix: '/api/Andon/Alarm' });
const history = useCubeEngine({ apiPrefix: '/api/Andon/History', pageSize: 10 });
</script>
```

```vue
<!-- 业务自写列（与 MES 同一用法）：写 #default 后元数据生成列整块让位 -->
<template>
  <CubeTable :context="ctx" :metrics="metrics">
    <el-table-column label="编号" prop="Id" width="90" />
    <el-table-column label="状态" prop="Status">
      <template #default="{ row }"><el-tag>{{ row.Status }}</el-tag></template>
    </el-table-column>
  </CubeTable>
</template>
```

```vue
<!-- 配置驱动：后端没配 meta 也能用，字段由页面自己给 -->
<template>
  <CubeTable :context="ctx" />
</template>

<script setup lang="ts">
const ctx = useCubeEngine({
  apiPrefix: '/api/Equipments/Equipment',
  fields: {
    listFields: [
      { name: 'Code', displayName: '编号', typeName: 'String' },
      { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
    ],
    addFields: [{ name: 'Code', displayName: '编号', typeName: 'String', required: true }],
  },
});
</script>
```

上下文三级解析（`CubeTable` 的 `context` prop → 父级 `inject(CubeEngineKey)` → 按当前路由自动创建）
与方案文档一致。若父级已 `useCubeEngine()` 而 `CubeTable` 没传 `context`，它会复用父级引擎，不会重复创建。

---

## 插槽

命名沿用 MES ListPage：`#actions` / `#actions-extra` / `#search-bar` / `#search-advanced`
/ `#metrics` / `#toolbar-extra` / `#table` / `#footer` / `#footer-extra` 是**加内容或换内容**，
不是换掉整段骨架。旧文档中的 `#toolbar`、`#pagination`、`#table-row-actions`、`#col-[prop]`、`#cell`
不是现役槽名；现役槽名与作用域如下，旧公开插槽与嵌入调用保持兼容。

| 插槽 | 作用域 | 默认渲染 | 用途 |
| --- | --- | --- | --- |
| `header` | `{ ctx }` | 无 | 页面身份/自定义页头内容；默认模板传入兼容页头（仅读屏 h1）。标准列表不显示可见标题/说明/页头导入；内嵌列表可不传 |
| `header-extra` | `{ ctx }` | 无 | 表格上方大卡片/大图表概览；按页折叠、默认展开、浏览器本地记忆，收起后只留工具栏展开入口 |
| `actions` | `{ ctx }` | 无（内置按钮仍在） | 操作区左侧业务按钮，排在「新增」之后 |
| `actions-extra` | `{ ctx }` | 无 | 工具栏右侧业务控件，位于右侧控件组最前 |
| `inline-cards` | `{ ctx }` | 无 | 工具栏左部操作之后的内联紧凑指标卡；不参与概览折叠；勾选行时由批量条替换 |
| `search` | `{ ctx }` | `CubeTableSearch` | **Cube 扩展**：整块换掉搜索区 |
| `search-bar` | `{ advanced, toggle, ctx }` | 搜索条（默认一行，可展开） | 换搜索栏那一行（自己管展开态时用） |
| `search-advanced` | `{ ctx, controls }` | 无 | 业务自带条件面板，展开后在搜索条下方渲染；有它时即使没有元数据条件也给展开入口 |
| `metrics` | `{ ctx, metrics }` | `metrics` 数组渲染 | 换合并工具栏中间的统计区 |
| `metrics-extra` | `{ ctx }` | 无 | 工具栏下方的补充指标/上下文条 |
| `toolbar-extra` | `{ ctx }` | 无 | 视图控制区追加控件（图表按钮等），排在页面说明/刷新/列设置/高级之前 |
| `table` | `{ ctx, data, loading }` | `CubeTableGrid` | 整块换掉表格（卡片视图等） |
| `default` | `{ visibleColumns, resetColumnVisibility }` | 按元数据生成列 | **业务自写列**，写了它生成列即让位 |
| `col-<字段名>` | `{ row, column, value, index }` | 内置按控件渲染 | 单列单元格替换，如 `#col-Status` |
| `row-actions` | `{ row, index, ctx }` | 编辑 / 删除（只读或无写权限时首键为查看） | 操作列按钮整列替换；按钮形态随意（文字 / 文字+图标 / 纯图标），列宽按实测按钮宽度自适应，超过 3 个收进「更多」 |
| `empty` | — | 「暂无数据」/失败原因 | 空态替换 |
| `footer` | `{ ctx, total, page, pageSize }` | `CubeTablePagination` | 整块换掉分页栏（含唯一总数） |
| `footer-extra` | `{ ctx }` | 无 | 在「共 N 条」旁追加（如已选条数），不要再放第二个总数 |
| `below-table` | `{ ctx }` | 无 | 表格下方补充概览（卡片/图表），与上方 `header-extra` 共用折叠状态 |
| `form` | `{ ctx }` | `CubeTableFormDialog` | 弹窗替换（要用 `el-drawer` 就在这里换） |
| `form-footer` | `{ ctx }` | 无 | 表单弹窗底部补充控件 |

子组件也可单独取用：`CubeTableToolbar` / `CubeTableActions` / `CubeTableAdvancedMenu` /
`CubeTableBatchBar` / `CubeTableSearch` / `CubeTableMetricList` / `CubeTableMetrics` /
`CubeTableColumnSetting` / `CubeTableGrid` / `CubeTablePagination` / `CubeTableFormDialog`，
全部以 `ctx` 为 prop（受控、可单测）。

---

## 搜索条：默认关键字 + 单个日期区间，其余收进「更多」

正常列表页的默认搜索区固定显示关键字与单个日期区间，不再在首行堆前两个元数据条件：

- **收起态**：关键字 + 单个日期区间与「更多 / 重置 / 查询」动作同一行；条件放不下时按容器宽度换行或纵向堆叠。日期只到天，使用一个范围选择器（日历图标、开始日期、结束日期），不拆成两个 datetime 输入。
- **日期区间与结束日**：选择后提交 `dtStart=YYYY-MM-DD`、`dtEnd=YYYY-MM-DD 23:59:59`，**结束日包含全天**；后端 `PageMetaBuilder` 将主时间搜索项 `dtStart` 的 `itemType` 设为 `Date`，前端按自然日展示，不暴露时分秒。
- **展开后**：在搜索条下方铺条件网格，关键字固定在首位，日期区间保留在网格内，其余条件按元数据铺格；动作行固定在**网格底部**：左侧「收起」，右侧「重置」「查询」。**查询后保持展开**；「收起」只收起布局，不丢弃已选值。
- **隐藏条件计数**：在「更多」上显示已生效但被折叠的条件数；深链或初始查询带入被折叠条件时自动展开，用户主动收起后不再自动弹开。
- **即时筛选**：选择即查询的页面保留自身语义，不添加不会生效或重复提交的「查询」按钮；重置/清空保持可用。审计日志等即时筛选页保留既有筛选布局。
- **自绘搜索与例外**：参数管理、值集等整块替换 `#search` 的页面也必须保留关键字 + 单个日期区间（只到天、结束日包含全天），不得拆成两个 datetime 输入；文件管理器、数据库诊断、无自然日期特殊页可列为例外，并在页面说明或规范中写明原因。
- 格内标签固定、控件吃满剩余宽度；`#search-advanced` 仍渲染在展开后的条件面板区（业务自带表单时用）。范围类（数值/时间）仍按元数据渲染子控件，日期区间按上一条使用单个范围选择器。
- 搜索区按容器宽度判断换行或纵向堆叠（侧栏展开变窄时同样生效），不只看视口宽度。

---

## 操作列：宽度自适应与「更多」收起

操作列宽度按单行动作自适应，旧固定 168px 会把「删除」裁成只剩图标：

- **≤3 个**动作全部直接显示，列宽逐个增长（2 个即默认列表的 编辑/删除 → 152px）；
- **超过 3 个**只露前 3 个，第 4 个位置是「更多」下拉，后加的动作一律收进下拉、不再撑宽列；
- 列宽取当前页各行动作数的最大值；行级 `visible(row)` 藏了动作的那一行不足 4 个时直接全显，不硬塞空的「更多」；
- 页面显式传 `grid.actionWidth` **只作下限**：实测更宽就以实测为准，写小了也不会把按钮裁成省略号。

两种动作来源走同一套收起规则，区别只在宽度怎么来：

| 动作来源 | 宽度 |
| --- | --- |
| `extraRowActions`（数据驱动） | `layoutRowActions` 按个数估算（`24 + n×56 + (n-1)×8`） |
| `#row-actions` 插槽（页面自写按钮） | `layoutMeasuredActions` 按实测：隐藏探针渲染首行按钮与「更多」，量出真实宽度再定列宽 |

业务页加行操作用数据驱动的 `extraRowActions`（而不是整列替换），后续新加的动作自动参与上述布局：

```vue
<CubeTable :extra-row-actions="[
  { key: 'dispatch', label: '派工', icon: Promotion, onClick: (row) => dispatch(row) },
  { key: 'suspend', label: '停用', type: 'warning', onClick: (row) => suspend(row),
    visible: (row) => row.Enable === true },
]" />
```

### 插槽动作（页面自写按钮）

按钮是页面自己写的，框架不知道它多宽（`text` 与 `link` 按钮、带不带图标、图标+文字都不一样），
所以在 `el-table` 之后渲染一层**隐藏探针**（`.ctg-probe`，`visibility:hidden` 仍参与布局）：

1. 用**动作最多的那一行**调插槽函数（行级 `v-if` 很常见，只量首行会把其他行的按钮裁掉），把每个操作节点摊平成「一个节点 = 一个操作」（`slotActions`）；
2. 量出每个按钮的真实宽度，有第 4 个动作时连「更多」样例一起量；
3. `layoutMeasuredActions(宽度数组, 更多宽度)` 得出列宽（`padding 24 + frame 4 + 按钮宽度和 + gap×间隔`）；
4. **量不到宽度**（jsdom、首帧未上屏、列表为空）时回落到按个数估算，列宽不会退化成 0。

页面代码不用改：`actionWidth` 写小了会被实测撑开，`el-button` 默认的 `margin-left` 也已在
`.ctg-actions` 里清掉（间距统一由 `gap: 8px` 提供，否则两个按钮的间距会比预期多 12px、刚好顶爆列宽）。

```vue
<CubeTable :grid="{ actionWidth: 150 }">
  <template #row-actions="{ row }">
    <el-button text type="primary" @click="edit(row)">编辑</el-button>
    <el-button text @click="toggle(row)">{{ row.Status ? '停用' : '启用' }}</el-button>
  </template>
</CubeTable>
```

画廊里三种形态各有变体可对照：`CubeTable/RowActionsSlotTextIcon`、
`CubeTable/RowActionsSlotText`（业务列表页同款，显式 150）、`CubeTable/RowActionsSlotIcon`。

---

## 宿主 props

| prop | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `context` | `CubeEngineContext` | `null` | 外部引擎；传入则不再自动创建 |
| `autoEngine` | `boolean` | `true` | 无 context 且无注入时是否按路由建引擎 |
| `apiPrefix` / `routePath` | `string` | — | 自动创建时指定实体 |
| `pageSize` | `number` | `20` | 自动创建时的每页条数 |
| `queryParams` | `() => Record<string, unknown>` | — | 惰性附加查询条件（MES `queryParams` 同名），每次取数/导出时合并 |
| `searchPlaceholder` | `string` | `'搜索关键字'` | 关键字框占位 |
| `showSearch` | `boolean` | `true` | 是否显示搜索区 |
| `metrics` | `CubeTableMetric[]` | `[]` | 统计指标（图标 / 名称 / 值 / 环比） |
| `showRefresh` | `boolean` | `true` | 工具栏右侧刷新按钮 |
| `pageSizes` | `number[]` | `[10,20,50]` | 每页条数档位（与 MES 同档） |
| `totalUnit` / `sizeUnit` | `string` | `'条'` | 「共 N 条」/「N 条/页」单位 |
| `columnsSetting` | `boolean` | `true` | 工具栏右侧「设置列」（localStorage 记忆） |
| `columnsStorageKey` | `string` | `cube-table:columns:{apiPrefix}` | 迁移旧配置时可显式指定 |
| `showAdd` / `showBatchDelete` | `boolean` | 跟随后端 | 添加按钮 / 选中态批量删除 |
| `showImport` / `showExport` | `boolean` | `true` | 高级菜单中的导入 / 导出入口（唯一入口）；`showAdvanced=false` 且 `showImport` 仍开启时，导入在工具栏保留唯一备用入口 |
| `showAdvanced` | `boolean` | `true` | 是否显示高级菜单；关闭后导出/删除全部/开发工具入口都不显示，导入若仍开启则在工具栏保留唯一导入备用入口 |
| `exportFormat` | `string` | `'xlsx'` | 高级菜单中排在首位的导出格式（五种格式始终都可用） |
| `importAccept` | `string` | — | 高级菜单导入文件框的文件类型限制 |
| `confirmDelete` | `boolean` | — | 删除二次确认（不传跟随 `pageSetting.doubleDelete`） |
| `extraRowActions` | `CubeRowAction[]` | `[]` | 操作列追加动作：排在内置 编辑（无写权限时改为查看）/删除 之后，参与列宽自适应与「更多」收起 |
| `grid` | `CubeGridFlags` | — | 勾选列 / 索引列 / 操作列 / 双击编辑；`grid.actionWidth` 只作下限，实测更宽时以实测为准 |
| `pageTitle` / `pageDescription` | `string` | 当前菜单名 / `remark` | 页面身份与说明；标准列表不显示可见标题，只供读屏 `h1` 与工具栏「页面说明」入口使用 |
| `pageIdentity` | `boolean` | `true` | 是否按独立页面输出读屏 `h1` 与页面说明入口；内嵌列表传 `false`（如设置中心的列表型设置项），不生成独立页头、页面说明入口与概览折叠开关（不传概览插槽即无概览折叠开关） |
| `showPageHelp` | `boolean` | `true` | 是否允许工具栏在存在页面说明文案时显示「页面说明」入口 |
| `headerActions` | `boolean` | — | **已弃用**：新增只固定在工具栏最左；保留仅为兼容既有调用 |

与 MES 的**有意差异**（其余口径一致）：

1. 列、条件、表单默认由 `meta` 元数据生成（MES 是页面各写一遍 `columns` / `formFields`）；
   要自己写列就用 `#default`。
2. 取数失败就地说明在表格空态里，不再顶部弹错误条（`ElMessage` 由引擎统一提示）。
3. 「图表」这类后台专属能力不属于组件：由页面经 `#toolbar-extra` 挂到工具栏右侧，位于「页面说明」「刷新」
   「设置列」之前、高级菜单左侧（共用 `core/views/components/ListChartButton.vue`；工具栏最左固定留给新增）。
   数字卡片默认经 `#inline-cards` 以紧凑小卡片挂在操作按钮之后，**不参与概览折叠**；配置 `layout.toolbar: false`
   可回退到上方/下方大卡片区（按页折叠概览，默认展开、浏览器本地记忆）。
4. 默认列表页不显示可见标题/眉题/说明行与页头总数；位置由多标签、侧栏、面包屑承担，说明由工具栏「页面说明」入口承担（有说明才显示），总数只留在分页左侧一处（数字加粗、千分位）。

---

## 默认页只有一条渲染路径

`core/views/index.vue` 现在只是 `CubeTable` 的薄壳：通过 `#header`（兼容页头）、`#header-extra`、`#inline-cards`、`#toolbar-extra`、`#below-table` 挂页面呈现扩展，其余全部交给组件。
旧的「双路径 + 灰度开关」已删除，理由是全仓真正需要兼容的面太小：

| 兼容对象 | 实测数量 | 处置 |
| --- | --- | --- |
| Section 覆盖页（`ListTableContent.vue` 等） | **1**（`/Admin/Parameter`） | 迁成自定义视图 `views/admin/parameter/index.vue`：`CubeTable` + `#col-Kind` 一个插槽，删掉整张手写表格 |
| 受控模式（父级传 `data` / `loading` / `total`） | **0** | 连同一组 props 与 emits 一起删除；要自己供数据请用 `#table` 插槽 |
| `?cubeTable=0/1` 灰度开关 | — | 删除 |
| MES 前端使用 Section 机制 | **0**（未调 `registerPageSections`） | 回流不涉及 |

`ListPageHeader` 仍保留为兼容包装：只输出读屏 `h1`，并同步标题/说明给工具栏页面说明入口，不再渲染可见标题。

副作用：`ListSearchBar` / `ListToolbar` / `ListTableContent` / `ListPagination` / `ListPageFooter`
这 5 个组件自此**在仓库内 0 引用**（此前默认页是唯一使用者；`ListPageHeader` 还有 2 处）。
它们是已发布包的公开导入路径，所以本次没有一并删除，见下表「旧 Section 组件下线」。

单列定制的参考实现：`apps/cube-admin/src/views/admin/parameter/index.vue`。


---

## 契约要点（排查问题时先看这里）

- **分页 1-based**：`pageIndex` / `pageSize` 由引擎发请求时现取当前页码补上，组件不各算一份。
- **查询参数**：关键字走 `q`；主时间区间走 `dtStart` / `dtEnd`，日期只到天，选择后 `dtStart=YYYY-MM-DD`、`dtEnd=YYYY-MM-DD 23:59:59`（结束日包含全天）；其余数值/时间区间按 `名称_min` / `名称_max` 两个键提交（与旧 Section 组件同口径）；
  `''` / `null` / `undefined` 被丢弃，但 **`0` 与 `false` 保留**（否则「数量=0」「启用=否」永远查不出来）。
- **读走集合路由，写走路径主键**：`GET {type}`（列表）、`POST {type}`（新增）、
  `PUT {type}/{id}`（编辑，body 只需带变更字段）、`DELETE {type}/{id}`（删除）。
  批量删除走 `DELETE {type}?ids=1,2,3`，条件删除走 `DELETE {type}?<搜索条件>`。
- **编辑/查看先取详情**：`GET {type}/{id}`。列表行是「显示态投影」（值集已翻译成标签、
  列可能不全），直接铺进表单会把标签当值提交。
- **整行回传前清洗 PascalCase 别名键**：回包里 `enable:true` 与 `Enable:1` 并存时，
  反序列化会取到后出现的旧值 → 实体与库里一致 → 更新被**静默忽略**（接口照样返回成功文案）。
- **详情回包期间的弹窗是骨架屏**：否则用户已经往默认值上敲了字，回包一到就把输入覆盖掉。
- **导入 0 行降级为警示**：后端 `import` 的 `message` 里「共0行」「成功[0]行」意味着一行都没落库
  （多半是表头和字段名/显示名对不上），此时报「成功」就是在骗人。
- **导出按 `Content-Type` 定扩展名**：xlsx 的 `spreadsheetml` 必须识别，否则会存成打不开的 `.bin`。
- **值集标签只有一个来源**：`LovSelect` 与 `core/components/LovSelect/lovStore.ts` 的会话级缓存。
  引擎**不**预拉 LOV、不另建缓存（`deps.lookup` 保留但默认不启用）。
- **枚举列不会停在码值**：`resolveColumnLabels()` 的 ENUM 快路径只读 `getCachedMeta()`、自己不拉 meta，
  而 `labelCache` 是普通 `Map`（非响应式）。所以 `useCubeTableLov` 先 `getMeta()` 播种、
  再把结果抄进本地响应式副本；共享缓存已命中时也必须抄，否则单元格会一直显示 `1` 而不是 `启用`。
  （`ListTableContent.vue` 这两个坑都在，本组件修掉了，没有回改旧组件。）
- **必填口径只有一个来源**：`core/utils/fieldControl.ts` 的 `isRequiredField()`，
  没有往 `FieldMeta` 里加草案设想的 `required` 同义字段。
  内置两例外：Boolean 开关恒有值；XCode 审计 auto-fill 列（CreateUserId/CreateTime/CreateIP/
  UpdateUserId/UpdateTime/UpdateIP，精确名大小写不敏感）由后端落库自动填充，不产客户端必填
  ——否则「用户不可见却必填」死锁新增（区域级多个页面同因）。

---

## 相对旧 Section 组件的口径改进

只影响本组件，不改动 `ListSearchBar.vue` / `ListTableContent.vue`：

1. 日期类单元格有格式化（`2026-10-19T08:30:00` → `2026-10-19 08:30:00`）。旧组件对 `date` / `time`
   两类没有分支，直接把后端原始串透出来。
2. 带内联字典 `dataSource` 的枚举字段在搜索区出下拉（旧组件只认 `lovCode`，这类字段退化成文本框）；
   反向也补了一处降级：`typeName === 'Enum'` 但没有 `lovCode` 时不再渲染空的 LOV。
3. 枚举值集列不再停在码值：先 `getMeta()` 播种再抄进本地响应式副本（见上面「契约要点」）。

---

## 还没做的（有意留给后续阶段）

| 项 | 现状 | 需要动的东西 |
| --- | --- | --- |
| 旧 Section 组件下线 | `ListSearchBar` / `ListToolbar` / `ListTableContent` / `ListPagination` / `ListPageFooter` 已 0 引用（实测：全仓含 MES 前端 `import` 命中数为 0），但文件与 `useSections` 的对应键仍在 | 方案 §7 P6：确认外部项目没有直接 import 这些路径后删除；`ListPageHeader` 保留为兼容包装（默认页与参数页在用） |
| `@newlifex/cube` | 未接入。该包已有 `loadFields/loadData/add/remove/deleteSelect` 全家桶，但 `cube-vue` 目前零引用 | 引擎数据层收敛到一处，属架构决策，不该由组件层单方向定 |
| 组件目录登记 | `docs/reference/component-catalog.md` 未加条目 | `add-component.md` 第 6 步要求登记；纯文档，留待评审后一并加 |
| 回流 SmartMES | MES 侧 `ListPage` 未改，仍用自身组件 | 待 Cube 侧单独验证通过后再定接入方式 |

---

## CT（组件视觉回归）

`CubeTable.story.ts` 当前定义 **12 个变体**，`CubeTable.ct.spec.ts` 覆盖默认结构、选中态批量条、高级菜单与像素基线：
`Default`（完整列表页结构 + 全控件形态一屏）、`ReadOnly`（只读时导出收在高级菜单）、`Empty`、`LoadFail`、`Metrics`（合并工具栏中的指标）、`InlineCards`（工具栏内紧凑指标卡，不参与概览折叠）、
`OneFilter`（只有一个条件时的搜索栏）、`FormDialog`、`RowActions`（内置动作 5 个：前 3 + 「更多」，
含展开下拉点选真实触发回调的行为断言）、`RowActionsSlotTextIcon` / `RowActionsSlotText` /
`RowActionsSlotIcon`（外部插槽的三种按钮形态：文字+图标 / 纯文字带 `actionWidth:150` / 纯图标，
均断言列宽容得下、超过 3 个收「更多」、下拉项点选仍走原回调）。
v2.7 列表工作区的行为断言（去可见页头、唯一总数、搜索展开动作、按页概览折叠等）随实现同步进 `CubeTable.ct.spec.ts` / 单测，最终以测试文件为准。
story 用内存版 `deps` 构造上下文，**不依赖后端**；基线目录 `*-snapshots/` 已在 `.gitignore` 内（各机自产）。

首次生成基线用 `--update-snapshots=missing`（`pnpm test:ct:update <过滤词>` 会把过滤词当成 mode 参数报错）；
不加 `=missing` 是**全量重写**模式，只在确认旧基线确实该整体更新时才用。

为了能在 gallery 里跑起来，动过两个既有文件，都不改任何组件行为：

| 文件 | 改动 | 为什么必须 |
| --- | --- | --- |
| `ct/stories.ts` | 加 1 行 import + 展开进 `stories` | 该文件自己的注释就规定「新增组件 story 只需在此处追加一行 import」；不注册则 `mountStory` 报「未知 story」 |
| `ct/vite.config.ts` | 配置虚拟模块的桩补上具名导出 `configData` / `currentEnv` | 原桩只给 `export default {}`，而 `core/configure/index.ts` 用的是具名导入 → 任何 import `core/utils/url` 的组件在 gallery 里整页白屏（报 `does not provide an export named 'configData'`）。形状对齐 `core/client.d.ts` 与 `vitest.config.unit.ts` 的同名桩 |

## 本地校验

```powershell
cd Cube/NewLife.Cube.Vue/web
pnpm exec vitest run --config vitest.config.unit.ts core/components/CubeTable core/engine
pnpm exec vue-tsc --build
pnpm exec eslint core/components/CubeTable core/engine core/utils/fieldMeta.ts
pnpm run check:theme
npx playwright test --config playwright-ct.config.ts --update-snapshots=missing CubeTable   # 首次生成基线
pnpm run test:ct          # 之后做像素比对
```

`vue-tsc --build` 在本机对 `apps/*` 与 `core/components/CbTable.vue` 有一批**既有**报错
（`DefaultRow` 与实体类型不匹配等），与本组件无关；判断口径是 `core/components/CubeTable`、
`core/engine`、`core/views/index.vue` 三处零报错。

测试文件与覆盖范围（v2.7 相关断言随实现同步中，最终以当前测试文件与运行结果为准）：

| 文件 | 覆盖 |
| --- | --- |
| `core/engine/__tests__/logic.spec.ts` | 参数过滤、导出扩展名、导入行数解析、列显隐合并、主键容错、整行清洗、日期格式、必填判定 |
| `core/engine/__tests__/createCubeEngine.spec.ts` | 首查/翻页/关键字/条件、附加条件、删除端点、批量删除与降级、删除全部、开发工具备份/下载/清空、提交校验与清洗、详情回显、导入 0 行、导出文件名、失败分支、换实体 |
| `core/engine/__tests__/useCubeEngine.spec.ts` | 路由推导、provide/inject、找不到引擎时报错、默认 deps 的解包与通知接线 |
| `__tests__/cubeTable.logic.spec.ts` | 搜索控件显示态、展开入口判定、列视图与主键列、工具栏/表格开关优先级、操作列自适应与收起、弹窗分档、单元格渲染 |
| `__tests__/useCubeTableActions.spec.ts` | 确认框取消不请求、`doubleDelete` 跟随后端、条数文案、导入复位、blob 落地后清空 |
| `__tests__/useCubeTableColumns.spec.ts` | 历史配置读取、按前缀分桶、迁移旧键、新增列默认显示、存储不可用不炸页 |
| `__tests__/CubeTableGrid.spec.ts` | 列头/行值/空值占位/0 与 false、值集翻译、图片附件、勾选列与操作列、操作列宽自适应与「更多」收起、`extraRowActions` 行级可见/禁用、插槽覆盖、双击编辑、业务自写列接管、`height=100%` 滚动模型、空态与失败态 |
| `__tests__/CubeTableSearch.spec.ts` | 收起态一行、展开后条件网格与底部动作行（左收起、右重置/查询）、无条件不给入口、深链自动展开、即时筛选语义、各类型条件出的控件、字典下拉、是/否三档、LOV 交 LovSelect、`#bar` 与 `#advanced` 接管 |
| `__tests__/CubeTableActions.spec.ts` | 按钮默认集、内联/独立模式差异、后端开关与页面意图优先级、只读收写入口、业务按钮排在内置之前、空行不渲染 |
| `__tests__/CubeTableBatchBar.spec.ts` | 未勾选不渲染、已选数量、批量启用/禁用请求、批量删除、取消选择、只读收写入口 |
| `__tests__/CubeTableAdvancedMenu.spec.ts` | 导入导出唯一入口按开关/权限/查询条件显隐、只读仅导出、首选导出格式排序、自定义导入文件类型、导出/导入/开发工具/删除全部命令 |
| `__tests__/CubeTableToolbar.spec.ts` | 左起新增/批量/业务/内联指标、右侧图表/页面说明/刷新/列设置/高级同一行、业务操作/指标/内联卡片/工具插槽转发、高级菜单唯一承载导入导出并透传格式与文件类型、高级菜单关闭时工具栏保留唯一导入备用入口、批量替换指标、无内容不渲染 |
| `__tests__/CubeTableMetrics.spec.ts` | 指标/分隔线/图标/环比、`#metrics` 接管、右侧「追加→齿轮→刷新」顺序、空行不渲染 |
| `__tests__/CubeTableColumnSetting.spec.ts` | 列清单、未记录视为显示、按记录取消勾选、set/reset 事件 |
| `__tests__/CubeTablePagination.spec.ts` | 「共 N 条」与单位、`prev,pager,next,jumper` 布局、每页条数独立下拉、档位默认与覆盖 |
| `__tests__/CubeTable.spec.ts` | 列表工作区骨架（概览 + 搜索 → 工具栏 → 表格 → 分页）、默认只输出读屏 `h1` 无可见页头、页面说明入口有说明才显示、内嵌列表不生成独立页头/帮助/概览开关、唯一总数、概览按页折叠且浏览器记忆、上下文三级解析优先级、区块开关、每个插槽的替换/追加边界、自写列转发、设置列持久化、失败就地说明、导出下载落地、导入导出仅由高级菜单承载 |
| `CubeTable.ct.spec.ts` + `CubeTable.story.ts` | 12 个变体的像素基线与行为：默认/只读/空态/失败/指标/内联指标/选中态批量条/高级菜单、主界面无常驻导入导出按钮、高级菜单唯一入口且按所选格式下载、勾选→批量删除带条数并弹确认、关键字回车走 `q`、重置回全量、设置列隐藏并落 localStorage、换每页条数回第 1 页、行内删除取消不动数据、编辑先取详情、操作列超 3 个收「更多」并点选触发、插槽动作三种形态（文字+图标 / 纯文字 / 纯图标）的实测列宽与收起、滚动模型（矮视口下验证页面不滚、分页在视口内、只有表体内滚）；v2.7 新行为断言以当前测试文件为准 |
