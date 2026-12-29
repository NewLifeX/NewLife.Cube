<script setup lang="ts">
/**
 * CubeTable 表格区（内置默认实现）
 *
 * 两种列来源，同一时间只用一种（与 MES ListPage 的取舍一致）：
 *   - 消费方写 `#default`（自写 `el-table-column`）→ 本组件不再按元数据生成列，
 *     并把 `visibleColumns` / `resetColumnVisibility` 放进插槽作用域供 `v-if` 用；
 *   - 不写 → 按 `meta` 的 list 字段生成列。
 * 勾选列 / 索引列 / 操作列在两种模式下都按 `pageSetting`（或显式 props）渲染。
 *
 * 渲染口径沿用 `core/views/components/ListTableContent.vue`（值集翻译、图片/附件、开关、
 * 色块、图标、Json/富文本折叠），但「怎么算」全部在 `cubeTable.logic.ts` 与 `useCubeTableLov`，
 * 本组件只做绑定与分支渲染。
 *
 * 布尔列中 `Enable` 一列渲染可点击开关，点击只提交主键 + Enable（后端 Update 为部分更新）；
 * 页面只读、无修改权限、字段不叫 `Enable` 或行缺主键时退化为只读开关，与 MVC 的 `SetEnable` 口径一致。
 *
 * 高度默认 `100%`：外层 `.table-wrap` 给出确定高度后，表头固定、只有数据区滚动，
 * 页面本身不出现滚动条（MES 列表页的滚动模型）。
 *
 * 插槽：
 *   - `#default`：自写列定义（整块接管数据列）；
 *   - `#row-actions="{ row, index }"`：整列操作按钮替换（默认 编辑 / 删除，无写权限时首键为 查看）；
 *   - 动态 `#col-<字段名>`（宿主 CubeTable 转发）：单列单元格替换，优先于内置渲染；
 *   - `#empty`：空态替换。
 * 未声明的属性（`row-key`、`stripe`、`size` 等）透传给内部 `el-table`。
 *
 * 操作列宽度按行自适应（`layoutRowActions` / `layoutMeasuredActions`）：
 * - 内置动作（查看或编辑 + 删除，再加 `extraRowActions`）按个数估算；
 * - `#row-actions` 插槽由页面自定义按钮（纯文字 / 文字+图标 / 纯图标），宽度只能量：
 *   本组件在隐藏探针里渲染「动作最多的那一行」的动作，量出每个按钮与「更多」的真实宽度后再定列宽。
 * 两者同一收起规则：≤3 个全部直显；>3 个只直显前 3 个，第 4 个位置是「更多」下拉。
 * 页面显式传 `actionWidth` 只作**下限**——写小了也不会把按钮裁成省略号。
 */
import { computed, nextTick, onMounted, ref, shallowRef, useSlots, watch, type VNode } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import * as ElementPlusIconsVue from '@element-plus/icons-vue';
import { ArrowDown, Delete, Edit, View } from '@element-plus/icons-vue';
import request from '../../utils/request';
import { getValueByKey, resolveAssetUrl } from '../../utils/url';
import { isInAppUrl, openLink } from '../../utils/navigation';
import { sanitizeHtml } from '../../utils/sanitize';
import { isBlankCell } from '../../engine/logic';
import {
  buildColumnViews,
  buildTreeRows,
  canToggleEnable,
  cellBoolean,
  cellLinkUrl,
  cellParts,
  cellRawValue,
  cellText,
  cellTitle,
  isDisplayBlankCell,
  isExpandableCell,
  linkTemplateHasValue,
  shouldShowOverflowTooltip,
  shouldRenderInlineSwitch,
  layoutMeasuredActions,
  layoutRowActions,
  MAX_DIRECT_ACTIONS,
  resolveGridFlags,
  splitRowActions,
  statCellText,
  type RowActionLayout,
} from './cubeTable.logic';
import { toActionNodes } from './slotActions';
import { useCubeTableLov } from './useCubeTableLov';
import { usePagePermissions } from '../../composables/usePagePermissions';
import { resolveFieldRenderer } from '../../engine/fieldRenderers';
import CubeTableSlotActions from './CubeTableSlotActions.vue';
import RenderVNodes from './RenderVNodes';
import type { CubeEngineContext } from '../../engine/types';
import type { CubeColumnView, CubeRowAction, CubeTableActions } from './types';

defineOptions({ inheritAttrs: false });

const props = withDefaults(
  defineProps<{
    ctx: CubeEngineContext;
    actions: CubeTableActions;
    /** 列显隐（宿主「设置列」的结果；null 表示未启用） */
    visibility?: Record<string, boolean> | null;
    /** 用户列序（宿主「设置列」的结果；空表示元数据顺序） */
    columnOrder?: string[] | null;
    columnFixed?: Record<string, 'left' | 'right' | ''> | null;
    /** 恢复默认列显隐（放进 #default 作用域供业务列 `v-if` 配套使用） */
    resetVisibility?: (() => void) | null;
    /** 表格高度：默认撑满 .table-wrap，交给 el-table 内部滚动 */
    height?: string | number;
    /** 勾选列 / 索引列 / 操作列 / 双击编辑：不传则跟随后端 pageSetting */
    selection?: boolean;
    indexColumn?: boolean;
    rowActions?: boolean;
    doubleClickEdit?: boolean;
    /** 树形表格是否默认展开全部节点；不传保持既有行为（默认展开） */
    treeExpandAll?: boolean;
    /** 操作列宽：不传按行自适应；传了只作下限（实测更宽时以实测为准） */
    actionWidth?: number;
    /** 操作列追加动作：排在内置 编辑（或查看）/删除 之后，一起参与自适应与「更多」收起 */
    extraRowActions?: CubeRowAction[];
  }>(),
  {
    visibility: null,
    columnOrder: null,
    columnFixed: null,
    resetVisibility: null,
    height: '100%',
    treeExpandAll: undefined,
    actionWidth: undefined,
    extraRowActions: () => [],
    selection: undefined,
    indexColumn: undefined,
    rowActions: undefined,
    doubleClickEdit: undefined,
  },
);

const slots = useSlots();
const { t } = useI18n();
const permissions = usePagePermissions(props.ctx);
/** 业务页自写了列定义，元数据生成列就整块让位 */
const customColumns = computed(() => Boolean(slots.default));

const rawColumns = computed(() =>
  buildColumnViews(props.ctx.listFields.value, props.visibility, {
    order: props.columnOrder,
    fixed: props.columnFixed,
  }),
);

function findColumnKey(keys: string[], candidates: string[]): string {
  const wanted = candidates.map((item) => item.toLowerCase());
  return keys.find((key) => wanted.includes(key.toLowerCase())) ?? '';
}

/** 有头像且有名称列时，把身份收成一列复合单元格，避免头像/名称拆成碎片 */
const identityAvatarKey = computed(() =>
  findColumnKey(
    rawColumns.value.map((column) => column.key),
    ['Avatar', 'AvatarImage'],
  ),
);

const identityNameKey = computed(() => {
  if (!identityAvatarKey.value) return '';
  const keys = rawColumns.value.map((column) => column.key);
  return findColumnKey(keys, ['DisplayName']) || findColumnKey(keys, ['Name']);
});

/** 身份列优先沿用名称列上的详情链接（用户列表 preset 把 url 打在 Name 上） */
const identityLinkColumn = computed(() => {
  const current = rawColumns.value.find((column) => column.key === identityNameKey.value);
  if (current?.field.url) return current;
  return (
    rawColumns.value.find((column) => column.key.toLowerCase() === 'name' && column.field.url) ?? current ?? null
  );
});

const columns = computed(() => {
  if (!identityNameKey.value) return rawColumns.value;
  const hideName =
    identityNameKey.value.toLowerCase() === 'displayname' &&
    Boolean(findColumnKey(rawColumns.value.map((column) => column.key), ['Name']));
  return rawColumns.value.filter((column) => {
    if (column.key === identityAvatarKey.value) return false;
    if (hideName && column.key.toLowerCase() === 'name') return false;
    return true;
  });
});

function identityTitle(row: Record<string, unknown>): string {
  return String(getValueByKey(row, 'DisplayName') ?? getValueByKey(row, 'Name') ?? '').trim();
}

function identityAccount(row: Record<string, unknown>): string {
  const account = String(getValueByKey(row, 'Name') ?? '').trim();
  return account ? `@${account}` : '';
}

function identityAvatar(row: Record<string, unknown>): string {
  const rawAvatar = identityAvatarKey.value
    ? getValueByKey(row, identityAvatarKey.value)
    : (getValueByKey(row, 'AvatarImage') ?? getValueByKey(row, 'Avatar'));
  return resolveAssetUrl(String(rawAvatar ?? ''));
}

function identityInitial(row: Record<string, unknown>): string {
  return Array.from(identityTitle(row) || identityAccount(row).slice(1))[0]?.toUpperCase() || '?';
}

/** 存在列宽区间的列时切 auto 布局：fixed 布局会忽略 min/max，区间自适应完全失效 */
const hasWidthRange = computed(() => columns.value.some((c) => c.tableLayout === 'auto'));
/**
 * 列宽绑定
 *
 * 定宽列直接给 width（auto 布局下浏览器同样遵循 width，不会被内容压缩）；
 * 区间列只给 min-width，不给 width：给了 width 后 Element Plus 会把它当成起始宽度写死，
 * 列宽既不随内容撑开，也抹平了「短内容窄、长内容宽」的自适应效果。
 */
function columnWidthBind(column: CubeColumnView): Record<string, unknown> {
  if (column.tableLayout === 'auto') return { minWidth: column.minWidth };
  return { width: column.width === 'auto' ? undefined : column.width };
}

function rowClassName(data: { row: Record<string, unknown> }): string {
  const value = data.row.__rowClass;
  return typeof value === 'string' ? value : '';
}

function cellClassName(data: { row: Record<string, unknown>; column: { property?: string } }): string {
  const map = data.row.__classes;
  const key = data.column.property;
  if (!map || typeof map !== 'object' || !key) return '';
  const classes = map as Record<string, unknown>;
  const camel = key === 'Id' ? 'id' : key.charAt(0).toLowerCase() + key.slice(1);
  const value = classes[key] ?? classes[camel];
  return typeof value === 'string' ? value : '';
}

/** 列单元格附加类：业务自定义样式 + auto 布局列的伸缩标记 */
/** 区间列的单元格宽度：min/max 交给 CSS 变量，内容在区间内按实际长度撑开 */
function flexStyle(column: CubeColumnView): Record<string, string> | undefined {
  if (column.minWidth === undefined && column.maxWidth === undefined) return undefined;
  const style: Record<string, string> = {};
  if (column.minWidth !== undefined) style['--ctg-min-width'] = String(column.minWidth) + 'px';
  if (column.maxWidth !== undefined) style['--ctg-max-width'] = String(column.maxWidth) + 'px';
  return style;
}

/** 区间列宽变量按列名索引：Element Plus 的 cell-style / header-cell-style 回调只带列对象，需按 property 找回变量 */
const widthRangeStyles = computed(() => {
  const styles: Record<string, Record<string, string>> = {};
  // 自写列自带宽度定义，不再套用元数据下发的区间
  if (customColumns.value) return styles;
  for (const column of columns.value) {
    if (column.tableLayout !== 'auto') continue;
    const style = flexStyle(column);
    if (style) styles[column.key.toLowerCase()] = style;
  }
  return styles;
});

/**
 * 区间列宽下发。
 * Element Plus 的 el-table-column style 只会落到隐藏列 DOM 上，真实 th/td 需要
 * 通过 el-table 的 cell-style / header-cell-style 回调写 CSS 变量。
 */
function widthRangeStyle(data: { column?: { property?: string } }): Record<string, string> | undefined {
  const key = data.column?.property?.toLowerCase();
  return key ? widthRangeStyles.value[key] : undefined;
}

function flexClass(column: CubeColumnView): string {
  const base = column.field.class ?? '';
  return column.tableLayout === 'auto' ? `${base} ctg-flex`.trim() : base;
}

/** 取该单元格的后端样式标记（success / danger 等），用于渲染结论态文本 */
function classOf(row: Record<string, unknown>, column: CubeColumnView): string {  const map = row.__classes;
  if (!map || typeof map !== 'object') return '';
  const classes = map as Record<string, unknown>;
  const name = column.field.name;
  const camel = name === 'Id' ? 'id' : name.charAt(0).toLowerCase() + name.slice(1);
  const value = classes[name] ?? classes[camel];
  return typeof value === 'string' ? value : '';
}
const rows = computed(() => props.ctx.list.value);
/** 树形列表：按父字段把扁平结果组装成父子层级（setting.tree 由后端元数据下发） */
const treeMode = computed(() => props.ctx.pageSetting.value?.tree === true);
const tableRows = computed(() => (treeMode.value ? buildTreeRows(rows.value as Record<string, unknown>[]) : rows.value));
const tableRowKey = computed(() => (treeMode.value ? 'id' : undefined));
const flags = computed(() => {
  // 分享页只提供只读列表，详情和业务动作接口不对匿名开放，整列操作与勾选都不渲染
  const sharing = props.ctx.sharing.value;
  return resolveGridFlags(
    {
      selection: sharing ? false : props.selection,
      indexColumn: props.indexColumn,
      rowActions: sharing ? false : props.rowActions,
      doubleClickEdit: sharing ? false : props.doubleClickEdit,
    },
    props.ctx.pageSetting.value,
    {
      update: permissions.canUpdate.value,
      delete: permissions.canDelete.value,
    },
  );
});
const lov = useCubeTableLov(
  () => columns.value,
  () => rows.value,
);

/** 当前页面查询参数，供链接 {page:参数名} 占位符使用 */
const pageParams = computed<Record<string, unknown>>(() => ({
  ...props.ctx.searchModel,
  q: props.ctx.keyword.value,
}));
const raw = (row: Record<string, unknown>, column: CubeColumnView) => cellRawValue(row, column);
const text = (row: Record<string, unknown>, column: CubeColumnView) =>
  cellText(column, raw(row, column), { lovLabel: lov.lovLabel, row, page: pageParams.value });
const parts = (row: Record<string, unknown>, column: CubeColumnView) =>
  cellParts(column, raw(row, column), { lovLabel: lov.lovLabel });
const blank = (row: Record<string, unknown>, column: CubeColumnView) => {
  const value = raw(row, column);
  return isBlankCell(value) || isDisplayBlankCell(column.field, value);
};

/** 结论类布尔列的文字：后端用 GetClass 标了 success/danger，就按成功/失败呈现，否则返回空串走开关分支 */
function conclusionText(row: Record<string, unknown>, column: CubeColumnView): string {
  const state = classOf(row, column);
  if (state !== 'success' && state !== 'danger') return '';
  return boolOf(row, column) ? t('grid.success') : t('grid.failure');
}
const boolOf = (row: Record<string, unknown>, column: CubeColumnView) => cellBoolean(raw(row, column));
const hrefOf = (row: Record<string, unknown>, column: CubeColumnView) =>
  resolveAssetUrl(String(raw(row, column) ?? ''));
/** 富文本单元格先清洗再交给 v-html，避免列表数据注入脚本 */
const htmlOf = (row: Record<string, unknown>, column: CubeColumnView) =>
  sanitizeHtml(String(raw(row, column) ?? ''));
const linkOf = (row: Record<string, unknown>, column: CubeColumnView) =>
  cellLinkUrl(column, row, pageParams.value);
const titleOf = (row: Record<string, unknown>, column: CubeColumnView) =>
  cellTitle(column, row, pageParams.value);
/** 链接模板没有有效行值时（如空 TraceId）回退普通单元格 */
const linkHasValue = (row: Record<string, unknown>, column: CubeColumnView) =>
  linkTemplateHasValue(column.field.url ?? '', row);

/**
 * 单元格链接点击。
 *
 * dataAction 存在时阻止跳转，先请求再刷新列表；
 * 其余站内同标签链接改用 vue-router，不重建整个页面。带修饰键的点击和 _blank
 * 仍交给浏览器，保留新标签打开等原生行为。
 */
async function onCellClick(
  event: MouseEvent,
  row: Record<string, unknown>,
  column: CubeColumnView,
): Promise<void> {
  const url = linkOf(row, column);
  if (column.field.dataAction) {
    event.preventDefault();
    if (!url) return;

    try {
      const method = column.field.dataAction.toLowerCase() === 'post' ? 'post' : 'get';
      const res = (await request({ url, method })) as
        | { message?: string; data?: { message?: string } }
        | undefined;
      // 兼容裸对象与 ApiResponse 包裹两种返回形态
      const message = res?.message ?? res?.data?.message;
      if (message) ElMessage.success(message);
      await props.ctx.refresh();
    } catch (err) {
      // 请求层已统一提示错误，这里兜底避免未捕获 rejection
      console.error('[CubeTable] cell action failed:', err);
    }
    return;
  }

  if (!url || column.field.target === '_blank' || !isInAppUrl(url)) return;
  if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;

  event.preventDefault();
  openLink(url);
}
/** `Enable` 列是否渲染可点击的启用/停用开关 */
const inlineSwitch = (column: CubeColumnView) =>
  shouldRenderInlineSwitch({
    fieldName: column.field.name,
    readOnly: props.ctx.pageSetting.value?.isReadOnly,
    canUpdate: permissions.canUpdate.value,
  });
const pkName = computed(() => props.ctx.listFields.value.find((field) => field.primaryKey)?.name ?? 'Id');
/** 行主键原值（大小写不敏感取值，保留原始类型供请求体回传） */
function rawKey(row: Record<string, unknown>): unknown {
  const name = pkName.value;
  if (row[name] !== undefined) return row[name];
  const lower = name.toLowerCase();
  const hit = Object.keys(row).find((key) => key.toLowerCase() === lower);
  return hit === undefined ? undefined : row[hit];
}
/** 正在提交的行键集合：只置灰被点的那一行，避免整表开关跟着禁用 */
const togglingKeys = ref(new Set<string>());
const rowKeyOf = (row: Record<string, unknown>) => String(rawKey(row) ?? '');

/**
 * 行内启用/停用：只提交主键 + Enable（后端 Update 为部分更新，未提交字段保持原值）。
 *
 * 其它字段（名称、修改时间等）一律不改，避免把列表里的旧快照整行写回。
 */
async function onToggleEnable(
  value: string | number | boolean,
  row: Record<string, unknown>,
  column: CubeColumnView,
): Promise<void> {
  const current = boolOf(row, column);
  const next = typeof value === 'boolean' ? value : cellBoolean(value);
  if (next === current) return;

  const key = rawKey(row);
  const keyText = String(key ?? '');
  if (keyText === '' || togglingKeys.value.has(keyText)) return;

  togglingKeys.value = new Set(togglingKeys.value).add(keyText);
  try {
    await request({
      url: `${props.ctx.apiPrefix.value}/${encodeURIComponent(keyText)}`,
      method: 'put',
      data: { [pkName.value]: key, [column.field.name]: next },
    });
    await props.ctx.refresh();
  } catch {
    // 请求层已统一提示失败，这里吞掉异常避免未捕获；开关回落到未切换状态
  } finally {
    const rest = new Set(togglingKeys.value);
    rest.delete(keyText);
    togglingKeys.value = rest;
  }
}
const tagsOf = (row: Record<string, unknown>, column: CubeColumnView) =>
  column.control === 'lov' && parts(row, column).length > 1 ? parts(row, column) : [];
const iconOf = (name: string) => (ElementPlusIconsVue as Record<string, unknown>)[name] ?? null;
const slotName = (column: CubeColumnView) => `col-${column.key}`;
/** 后端下发 view 名时优先交给已注册的字段渲染器，未注册则回退内置控件 */
const fieldRendererOf = (column: CubeColumnView) => resolveFieldRenderer(column.field);

/**
 * 内置行操作：主操作在「编辑 / 查看」里二选一，删除走确认层不直连引擎。
 *
 * 对齐 MVC `_List_Data_Action`：页面可写且有修改权限时只给「编辑」；
 * 整页只读或没有修改权限时降级为「查看」，保留详情入口。两者互斥，不再并列。
 */
const canEdit = computed(() => !flags.value.readOnly && permissions.canUpdate.value);
const builtinRowActions = computed<CubeRowAction[]>(() => {
  const actions: CubeRowAction[] = [
    canEdit.value
      ? { key: '__edit', label: t('button.edit'), icon: Edit, type: 'primary', onClick: (row) => void props.ctx.openEdit(row) }
      : { key: '__view', label: t('perm.detail'), icon: View, type: 'primary', onClick: (row) => void props.ctx.openView(row) },
  ];
  if (!flags.value.readOnly && permissions.canDelete.value) {
    actions.push({ key: '__remove', label: t('button.delete'), icon: Delete, type: 'danger', onClick: (row) => void props.actions.removeRow(row) });
  }
  return actions;
});

/**
 * 双击与操作列同一口径：可编辑进编辑，否则进查看（对齐 MVC 首个 `.editcell` 链接）。
 * 受魔方设置「表格双击事件」（CubeSetting.EnableTableDoubleClick）下发的开关控制，关闭时无动作。
 */
function onRowDblClick(row: Record<string, unknown>): void {
  if (!flags.value.doubleClickEdit) return;
  if (canEdit.value) void props.ctx.openEdit(row);
  else void props.ctx.openView(row);
}

/** 某一行的完整动作列表：内置在前、业务追加在后，行级不可见的剔除 */
const rowActionsOf = (row: Record<string, unknown>): CubeRowAction[] => [
  ...builtinRowActions.value,
  ...(props.extraRowActions ?? []).filter((action) => !action.visible || action.visible(row)),
];

// 列宽取当前页各行动作数的最大值：个别行藏了动作不至于把「更多」挤变形；
// 列表为空时按内置动作给宽。宽度按按钮文案估算，换语言不会把「删除」挤成「删除…」
const actionLayout = computed(() => {
  const all = rows.value.map((row) => rowActionsOf(row));
  const widest = all.reduce<CubeRowAction[]>(
    (best, current) => (current.length > best.length ? current : best),
    [],
  );
  const actions = widest.length ? widest : builtinRowActions.value;

  // 收起时前 3 个直显，第 4 个位置是「更多」；labels 长度需与单元数对齐才能按文案估宽
  const labels =
    actions.length > MAX_DIRECT_ACTIONS
      ? [...actions.slice(0, MAX_DIRECT_ACTIONS).map((action) => action.label), t('grid.more')]
      : actions.map((action) => action.label);

  return layoutRowActions(actions.length, labels);
});
const resolvedActionWidth = computed(() => Math.max(props.actionWidth ?? 0, adaptiveActionWidth.value));

/** 页面是否用 `#row-actions` 整列替换了操作按钮 */
const hasActionSlot = computed(() => Boolean(slots['row-actions']));

/** 取某行的插槽动作节点；每次调用都会重新执行插槽函数（同一个 vnode 不能挂两处） */
function actionNodesOf(row: Record<string, unknown>, index: number): VNode[] {
  const slot = slots['row-actions'];
  return slot ? toActionNodes(slot({ row, index, ctx: props.ctx })) : [];
}

/** 隐藏探针节点（动作最多的那一行，只用于量宽，不上屏） */
const probeNodes = shallowRef<VNode[]>([]);
/** 各操作实测宽度（px）；空数组表示尚未量到 */
const probeWidths = ref<number[]>([]);
/** 「更多」按钮实测宽度 */
const moreWidth = ref(0);
const probeRef = ref<HTMLElement | null>(null);

/**
 * 数据或插槽变了就重算探针节点，并清掉旧宽度（避免拿上一页的按钮宽度定列宽）。
 *
 * 取「动作最多的那一行」而不是首行：行级 `v-if` 很常见（待接单的行多一个「接单」），
 * 只量首行会把其他行的按钮裁掉。这里只调插槽函数比个数，不上屏。
 */
function syncProbe() {
  probeWidths.value = [];
  moreWidth.value = 0;
  if (!hasActionSlot.value) {
    probeNodes.value = [];
    return;
  }
  let widest: VNode[] = [];
  rows.value.forEach((row, index) => {
    const nodes = actionNodesOf(row, index);
    if (nodes.length > widest.length) widest = nodes;
  });
  probeNodes.value = widest;
}

// 列表整体换了（翻页 / 重新取数）就重量：行数或行内容变了都可能带出新的动作组合
watch([() => rows.value, hasActionSlot], syncProbe, { immediate: true });

async function measureProbe() {
  await nextTick();
  const host = probeRef.value;
  if (!host) return;
  const items = Array.from(host.querySelectorAll<HTMLElement>('.ctg-probe-item'));
  const count = probeNodes.value.length;
  if (!count || items.length < count) return;
  const widths = items.map((el) => Math.round(el.getBoundingClientRect().width));
  const measured = widths.slice(0, count);
  // jsdom / 尚未上屏时量不到布局：保留空值回落估算，绝不能把列宽量成 0
  if (measured.some((w) => w <= 0)) return;
  probeWidths.value = measured;
  moreWidth.value = widths.length > count ? widths[count] : 0;
}

onMounted(() => void measureProbe());
watch(probeNodes, () => void measureProbe(), { flush: 'post' });

/** 插槽动作的布局：量到宽度按实测；首帧 / jsdom 按节点数估算 */
const slotLayout = computed<RowActionLayout | null>(() => {
  if (!hasActionSlot.value) return null;
  return probeWidths.value.length
    ? layoutMeasuredActions(probeWidths.value, moreWidth.value)
    : layoutRowActions(probeNodes.value.length);
});

const adaptiveActionWidth = computed(() => slotLayout.value?.width ?? actionLayout.value.width);

/** 单行拆成「直接按钮」与「收进更多」两段（按行判定，不足 4 个不硬塞空的「更多」） */
const splitOf = (row: Record<string, unknown>) => splitRowActions(rowActionsOf(row));
const onAction = (action: CubeRowAction, row: Record<string, unknown>) => void action.onClick(row);

/** 统计行：后端在列表回包里给了 `stat`（`Pager.RetrieveState` 的汇总实体）才渲染 */
const statRow = computed(() => props.ctx.stat?.value ?? null);

/**
 * 统计行取值：按列的 `prop` 找回字段视图，再按 MVC `_List_Data_Stat` 的口径给文案。
 * Element Plus 的 summary-method 按「表格列」回调，勾选/序号/操作列没有 prop，直接留空。
 */
function summaryMethod({ columns: tableColumns }: { columns: Array<{ property?: string }> }): string[] {
  const byKey = new Map(columns.value.map((column) => [column.key, column]));

  return tableColumns.map((tableColumn) => {
    const column = tableColumn.property ? byKey.get(tableColumn.property) : undefined;
    return column ? statCellText(column, statRow.value, t('grid.totalLabel')) : '';
  });
}
</script>

<template>
  <el-table
    v-bind="$attrs"
    v-loading="ctx.loading.value"
    :data="tableRows"
    :height="height"
    :row-key="tableRowKey"
    :tree-props="treeMode ? { children: 'children' } : undefined"
    :default-expand-all="treeMode ? (treeExpandAll ?? true) : false"
    :row-class-name="rowClassName"
    :row-style="{ height: 'var(--cube-density-row-height)' }"
    :cell-style="widthRangeStyle"
    :header-cell-style="widthRangeStyle"
    :cell-class-name="cellClassName"
    :show-summary="!!statRow"
    :summary-method="summaryMethod"
    :table-layout="hasWidthRange ? 'auto' : 'fixed'"
    :style="{ '--ctg-action-width': resolvedActionWidth + 'px' }"
    class="ctg"
    @selection-change="(sel: Record<string, unknown>[]) => ctx.setSelected(sel)"
    @row-dblclick="onRowDblClick"
  >
    <template #empty>
      <slot name="empty">
        <!-- 取数失败时把原因就地说明，而不是留一片空白让人以为没数据 -->
        <span class="ctg-empty">{{ ctx.error.value || t('grid.empty') }}</span>
      </slot>
    </template>

    <el-table-column v-if="flags.selection" type="selection" width="46" align="center" />
    <el-table-column v-if="flags.indexColumn" type="index" label="#" width="60" align="center" />

    <!-- 业务自写列：与 MES ListPage 同一用法，列宽/渲染/操作按钮都由页面决定。
         visibleColumns / resetColumnVisibility 进作用域，供自写列做 v-if -->
    <slot
      v-if="customColumns"
      name="default"
      :visibleColumns="visibility ?? {}"
      :resetColumnVisibility="resetVisibility"
    />

    <template v-else>
      <el-table-column
        v-for="column in columns"
        :key="column.key"
        :label="column.label"
        :prop="column.key"
        v-bind="columnWidthBind(column)"
        :min-width="column.minWidth"
        :align="column.align"
        :fixed="column.fixed"
        :class-name="flexClass(column)"
        :show-overflow-tooltip="column.tableLayout === 'auto' ? false : shouldShowOverflowTooltip(column)"
      >
        <!-- 单单元格插槽：有页面自定义时整格替换；区间列外面按内容宽度收缩，让单元格按真实文本宽度参与定宽 -->
        <template v-if="$slots[slotName(column)]" #default="scope">
          <span :class="{ 'ctg-cell-slot-auto': column.tableLayout === 'auto' }">
            <slot
              :name="slotName(column)"
              :row="scope.row"
              :column="column"
              :value="raw(scope.row, column)"
              :index="scope.$index"
            />
          </span>
        </template>

        <template v-else #default="scope">
          <!-- 字段级渲染器：后端声明 view，前端按名注册；未注册时回退内置控件 -->
          <component
            v-if="fieldRendererOf(column)"
            :is="fieldRendererOf(column)?.component"
            v-bind="fieldRendererOf(column)?.props"
            :field="column.field"
            :column="column"
            :value="raw(scope.row, column)"
            :row="scope.row"
            :ctx="ctx"
          />
          <component
            :is="identityLinkColumn?.field.url && linkHasValue(scope.row, identityLinkColumn) ? 'a' : 'div'"
            v-else-if="column.key === identityNameKey"
            class="ctg-identity"
            :href="identityLinkColumn?.field.url ? linkOf(scope.row, identityLinkColumn) || undefined : undefined"
            :target="identityLinkColumn?.field.target === '_blank' ? '_blank' : undefined"
            @click="identityLinkColumn?.field.url ? onCellClick($event, scope.row, identityLinkColumn) : undefined"
          >
            <img
              v-if="identityAvatar(scope.row)"
              class="ctg-identity-avatar"
              :src="identityAvatar(scope.row)"
              :alt="identityTitle(scope.row)"
            />
            <span v-else class="ctg-identity-fallback">{{ identityInitial(scope.row) }}</span>
            <span class="ctg-identity-copy">
              <strong>{{ identityTitle(scope.row) || '—' }}</strong>
              <span v-if="identityAccount(scope.row)">{{ identityAccount(scope.row) }}</span>
            </span>
          </component>

          <!-- 列表链接：支持 {字段} 与 {page:参数} 占位符，dataAction 时走 AJAX 后刷新 -->
          <el-link
            v-else-if="column.field.url && linkHasValue(scope.row, column)"
            type="primary"
            :href="linkOf(scope.row, column) || undefined"
            :target="column.field.target === '_blank' ? '_blank' : '_self'"
            :title="titleOf(scope.row, column) || undefined"
            @click="onCellClick($event, scope.row, column)"
          >
            {{ text(scope.row, column) || column.label }}
          </el-link>

          <span v-else-if="blank(scope.row, column)" class="ctg-blank">—</span>

          <el-image
            v-else-if="column.control === 'image'"
            class="ctg-image"
            :src="hrefOf(scope.row, column)"
            :preview-src-list="[hrefOf(scope.row, column)]"
            preview-teleported
            fit="cover"
          />

          <el-link
            v-else-if="column.control === 'file'"
            type="primary"
            :href="hrefOf(scope.row, column)"
            target="_blank"
          >
            {{ t('grid.viewFile') }}
          </el-link>

          <!-- 结论类布尔列（如日志成功/失败）：后端给了 success/danger 样式标记，按文字呈现而不是开关，
               审计时一眼能看出结论；可切换的 Enable 列不走这里 -->
          <span
            v-else-if="column.control === 'boolean' && conclusionText(scope.row, column)"
            :class="`ctg-state ctg-state-${classOf(scope.row, column)}`"
          >
            {{ conclusionText(scope.row, column) }}
          </span>

          <!-- 启用/停用：Enable 列可点（只改本行 Enable），写入中只置灰该行，其它布尔列保持只读 -->
          <el-switch
            v-else-if="column.control === 'boolean' && inlineSwitch(column)"
            :model-value="boolOf(scope.row, column)"
            :loading="togglingKeys.has(rowKeyOf(scope.row))"
            :disabled="!canToggleEnable({
              control: column.control,
              fieldName: column.field.name,
              key: rawKey(scope.row),
              readOnly: ctx.pageSetting.value?.isReadOnly,
              canUpdate: permissions.canUpdate.value,
            })"
            @change="(value: string | number | boolean) => onToggleEnable(value, scope.row, column)"
          />

          <el-switch
            v-else-if="column.control === 'boolean'"
            :model-value="boolOf(scope.row, column)"
            disabled
          />

          <span
            v-else-if="column.control === 'color'"
            class="ctg-color"
            :style="{ background: text(scope.row, column) || 'transparent' }"
            :title="text(scope.row, column)"
          />

          <span v-else-if="column.control === 'icon'" class="ctg-icon">
            <el-icon v-if="iconOf(text(scope.row, column))">
              <component :is="iconOf(text(scope.row, column))" />
            </el-icon>
            <template v-else>{{ text(scope.row, column) }}</template>
          </span>

          <el-popover v-else-if="isExpandableCell(column.control)" :width="360" trigger="click" placement="top">
            <template #reference>
              <span class="ctg-expandable" :title="text(scope.row, column)">{{ text(scope.row, column) }}</span>
            </template>
            <div class="ctg-full">
              <span
                v-if="column.control === 'html' && column.field.itemType === 'html'"
                v-html="htmlOf(scope.row, column)"
              />
              <pre v-else>{{ raw(scope.row, column) }}</pre>
            </div>
          </el-popover>

          <span v-else-if="tagsOf(scope.row, column).length" class="ctg-tags">
            <el-tag
              v-for="tag in tagsOf(scope.row, column)"
              :key="tag"
              effect="plain"
              round
              size="small"
            >
              {{ tag }}
            </el-tag>
          </span>

          <span v-else-if="classOf(scope.row, column)" :class="`ctg-state ctg-state-${classOf(scope.row, column)}`" :title="text(scope.row, column) || undefined">
            {{ text(scope.row, column) }}
          </span>

          <!-- 兜底文本：auto 布局的列关掉了引擎的 show-overflow-tooltip，这里用原生 title 兜住「鼠标移上去看全文」 -->
          <span v-else :title="titleOf(scope.row, column) || text(scope.row, column) || undefined">{{ text(scope.row, column) }}</span>
        </template>
      </el-table-column>
    </template>

    <el-table-column
      v-if="flags.rowActions"
      :label="t('common.actions')"
      :width="resolvedActionWidth"
      :min-width="resolvedActionWidth"
      class-name="ctg-action-column"
      label-class-name="ctg-action-column"
      fixed="right"
      align="right"
    >
      <!-- 页面整列替换：只直显前 3 个，其余进「更多」；列宽由上面的探针实测撑开 -->
      <template v-if="hasActionSlot" #default="scope">
        <CubeTableSlotActions :nodes="actionNodesOf(scope.row, scope.$index)" />
      </template>
      <template v-else #default="scope">
        <!-- 单一元素根：el-table-column 会用空行对象试渲染一次本插槽做列注册，
             裸 v-for 的片段会被它采纳进 hidden-columns 多挂一份按钮（元素根则不参与） -->
        <span class="ctg-actions">
          <el-button
            v-for="action in splitOf(scope.row).direct"
            :key="action.key"
            link
            :type="action.type ?? 'primary'"
            :icon="action.icon"
            :disabled="action.disabled ? action.disabled(scope.row) : false"
            @click="onAction(action, scope.row)"
          >
            {{ action.label }}
          </el-button>
          <el-dropdown
            v-if="splitOf(scope.row).overflow.length"
            trigger="click"
            class="ctg-more"
            @command="(index: number) => onAction(splitOf(scope.row).overflow[index], scope.row)"
          >
            <el-button link type="primary">
              {{ t('grid.more') }}<el-icon><ArrowDown /></el-icon>
            </el-button>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item
                  v-for="(action, index) in splitOf(scope.row).overflow"
                  :key="action.key"
                  :command="index"
                  :disabled="action.disabled ? action.disabled(scope.row) : false"
                >
                  {{ action.label }}
                </el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </span>
      </template>
    </el-table-column>
  </el-table>

  <!-- 插槽动作的隐藏探针：渲染动作最多那一行的每个操作 + 一个「更多」样本，只为量真实宽度；
       visibility:hidden 仍参与布局，且不上屏、不进无障碍树、不影响横向滚动 -->
  <div v-if="hasActionSlot" ref="probeRef" class="ctg-probe" aria-hidden="true">
    <span v-for="(node, index) in probeNodes" :key="index" class="ctg-probe-item">
      <RenderVNodes :nodes="[node]" />
    </span>
    <span v-if="probeNodes.length > MAX_DIRECT_ACTIONS" class="ctg-probe-item">
        <el-button link type="primary">{{ t('grid.more') }}<el-icon><ArrowDown /></el-icon></el-button>
    </span>
  </div>
</template>

<style scoped>
.ctg {
  --el-table-header-bg-color: var(--el-fill-color-light);
  --el-table-row-hover-bg-color: var(--wb-row-hover);
  --el-table-border-color: var(--el-border-color-lighter);
  font-size: 13px;
}

/* 表头浅色底、弱化文字；行高与表头高随密度变量缩放 */
.ctg :deep(th.el-table__cell) {
  height: var(--cube-table-header-height, 44px);
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 500;
}

.ctg :deep(td.el-table__cell) {
  height: var(--cube-table-row-height, var(--cube-density-row-height, 54px));
  transition: background-color 0.12s;
}

.ctg :deep(.el-table__body tr:hover > td.el-table__cell) {
  background-color: var(--wb-row-hover);
}

/* 表格卡底部由分页栏的 border-top 分隔；最后一行不再叠一条底边线 */
.ctg :deep(.el-table__body tr:last-child > td.el-table__cell) {
  border-bottom: 0;
}
.ctg :deep(.el-table__inner-wrapper::before) {
  display: none;
}

.ctg-blank,
.ctg-empty {
  color: var(--el-text-color-secondary);
}

/* 后端 GetClass 下发的结论态（成功/失败、启用/停用等）；成功/失败用柔和胶囊和状态符号提高扫读速度 */
.ctg-state {
  font-weight: 500;
}

.ctg-state-success {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 2px 10px 2px 8px;
  border: 1px solid var(--el-color-success-light-7);
  border-radius: 999px;
  color: var(--el-color-success-dark-2);
  background: linear-gradient(135deg, var(--el-color-success-light-9) 0%, var(--el-color-success-light-8) 100%);
  box-shadow: var(--el-box-shadow-lighter);
  font-weight: 600;
  font-size: 12px;
  line-height: 20px;
}

.ctg-state-danger,
.ctg-state-error {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 2px 10px 2px 8px;
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 999px;
  color: var(--el-color-danger-dark-2);
  background: linear-gradient(135deg, var(--el-color-danger-light-9) 0%, var(--el-color-danger-light-8) 100%);
  box-shadow: var(--el-box-shadow-lighter);
  font-weight: 600;
  font-size: 12px;
  line-height: 20px;
}

.ctg-state-success::before {
  content: '✓';
  font-size: 12px;
  line-height: 1;
}

.ctg-state-danger::before,
.ctg-state-error::before {
  content: '✕';
  font-size: 11px;
  line-height: 1;
}

.ctg-state-warning {
  color: var(--el-color-warning);
}

.ctg-state-info,
.ctg-state-primary {
  color: var(--el-color-primary);
}
.ctg-image {
  width: 32px;
  height: 32px;
  border-radius: var(--el-border-radius-small);
}
.ctg-color {
  display: inline-block;
  width: 20px;
  height: 20px;
  border: 1px solid var(--el-border-color);
  border-radius: var(--el-border-radius-small);
  vertical-align: middle;
}
.ctg-icon {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.ctg-expandable {
  display: inline-block;
  max-width: 100%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  vertical-align: bottom;
  cursor: pointer;
  color: var(--el-color-primary);
}
.ctg-full {
  max-height: 260px;
  overflow: auto;
  font-size: 12px;
}
.ctg-tags {
  display: inline-flex;
  flex-wrap: wrap;
  gap: 4px;
}
/* 操作列单元格：按钮与「更多」同排流式布局 */
.ctg-identity {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.ctg-identity-avatar,
.ctg-identity-fallback {
  width: 32px;
  height: 32px;
  flex: none;
  border-radius: 50%;
  object-fit: cover;
}

.ctg-identity-fallback {
  display: grid;
  place-items: center;
  background: var(--el-color-primary-light-8);
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 700;
}

.ctg-identity-copy {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.ctg-identity-copy strong,
.ctg-identity-copy span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.ctg-identity-copy span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.ctg-actions {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}
/* auto 布局可能把右固定列的内部宽度压到单元格自然宽度；
   操作列同时约束 width/min-width，保持自适应列继续工作而不裁切行操作。 */
.ctg :deep(.ctg-action-column) {
  width: var(--ctg-action-width) !important;
  min-width: var(--ctg-action-width) !important;
}
.ctg :deep(colgroup col:last-child) {
  width: var(--ctg-action-width) !important;
}
/* 按钮间距统一由 flex gap 提供：取消 el-button 默认 margin-left，避免双倍间距
   把「删除」顶出列宽（与工具栏 .cta 同一口径） */
.ctg-actions :deep(.el-button + .el-button) {
  margin-left: 0;
}
/* 「更多」与直接按钮同排：下拉是行内元素，去掉它自带的基线偏移 */
.ctg-more {
  vertical-align: middle;
}
/* 插槽动作的探针：移到视口上方量宽，不参与页面布局 */
.ctg-probe {
  position: absolute;
  top: -9999px;
  left: 0;
  display: flex;
  gap: 8px;
  visibility: hidden;
  pointer-events: none;
}
.ctg-probe-item {
  display: inline-flex;
}
.ctg :deep(.text-danger),
.ctg :deep(.danger) {
  color: var(--el-color-danger);
}
.ctg :deep(.text-success),
.ctg :deep(.success) {
  color: var(--el-color-success);
}
.ctg :deep(.text-warning),
.ctg :deep(.warning) {
  color: var(--el-color-warning);
}
.ctg :deep(.text-info),
.ctg :deep(.info) {
  color: var(--el-color-info);
}
.ctg :deep(tr.danger > td.el-table__cell) {
  background: var(--el-color-danger-light-9);
}
.ctg :deep(tr.warning > td.el-table__cell) {
  background: var(--el-color-warning-light-9);
}
.ctg :deep(tr.success > td.el-table__cell) {
  background: var(--el-color-success-light-9);
}

/* auto 布局下 Element Plus 不认 minWidth，改用 CSS 单元格最小宽度兜住区间下限，超过上限再省略 */
/* 区间由列上的 CSS 变量给出，未声明时回退到 Element Plus 的 80px 默认下限 */
.ctg :deep(th.ctg-flex) {
  min-width: var(--ctg-min-width, 80px);
  max-width: var(--ctg-max-width, none);
}

.ctg :deep(td.ctg-flex) {
  min-width: var(--ctg-min-width, 80px);
  max-width: var(--ctg-max-width, none);
  overflow: hidden;
}

/* 区间列的内容贴左且按真实宽度参与定宽：容器取 fit-content，内容自然宽度参与定宽，列宽才能随内容撑开；
   若拉满单元格宽度，整列会被同列最宽内容一次性撑到上限 */
.ctg .ctg-cell-slot-auto {
  display: inline-block;
  max-width: 100%;
}

/* 区间列内的文本兜底：超过上限后由容器宽度省略 */
.ctg .ctg-cell-slot-auto :deep(.cell-text) {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.ctg :deep(th.ctg-flex .cell) {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.ctg :deep(td.ctg-flex .cell) {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
</style>
