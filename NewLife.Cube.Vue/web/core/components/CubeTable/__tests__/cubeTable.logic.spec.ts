/**
 * `cubeTable.logic.ts` 纯函数单测
 *
 * 覆盖：搜索控件显示态（含 LOV 降级与内联字典升级）、条件折叠、列视图与主键列、
 * 工具栏/表格开关优先级、弹窗分档、单元格文本与值集多值、溢出提示判定。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/cubeTable.logic.spec.ts
 */
import { describe, expect, it } from 'vitest';
import {
  BOOLEAN_FILTER_OPTIONS,
  FILE_EXISTS_OPTIONS,
  applyLinkTemplate,
  buildColumnViews,
  buildSearchControl,
  buildSearchControls,
  countActiveHiddenSearch,
  buildToolbarPayload,
  canBatchEnable,
  batchResultText,
  shouldRefreshAfterBatch,
  canToggleEnable,
  cellBoolean,
  cellLinkUrl,
  cellParts,
  cellRawValue,
  cellText,
  cellTitle,
  dictLabel,
  fieldHeader,
  formatDecimalCell,
  formatDotNetDate,
  formatGmkCell,
  formatMoneyCell,
  formatPercentCell,
  formatTimeItemCell,
  formatTimeSpanCell,
  formatTimeStampCell,
  linkTemplateHasValue,
  mergeColumnOrder,
  normalizeTextAlign,
  parseColumnOrder,
  parseToolbarResult,
  showSearchToggle,
  sortByOrder,
  defaultColumnsStorageKey,
  dialogShapeFor,
  isDisplayBlankCell,
  isExpandableCell,
  isOverflowTooltipCell,
  shouldShowOverflowTooltip,
  shouldRenderInlineSwitch,
  layoutMeasuredActions,
  layoutRowActions,
  normalizeMulti,
  resolveGridFlags,
  resolveToolbarFlags,
  splitRowActions,
  statCellText,
  toolbarKeyField,
  toolbarQueryString,
  truncate,
} from '../cubeTable.logic';
import { FIELDS } from './fakeCtx';
import type { FieldMeta } from '../../../types/field';
import type { CubeColumnView } from '../types';

const view = (field: FieldMeta): CubeColumnView => buildColumnViews([field])[0];

describe('CubeTable/logic 搜索控件显示态', () => {
  it('应该用字段名作键 当普通文本条件时', () => {
    const control = buildSearchControl(FIELDS.name);
    expect(control.kind).toBe('text');
    expect(control.key).toBe('Name');
    expect(control.maxKey).toBeNull();
    expect(control.options).toEqual([]);
    expect(control.span).toBe(1);
  });

  it('应该识别大基数用户字段 当 itemType=user 时', () => {
    const control = buildSearchControl({ name: 'UserId', displayName: '用户', typeName: 'Int32', itemType: 'user' });
    expect(control.kind).toBe('user');
    expect(control.key).toBe('UserId');
  });

  it('应该拆成 min/max 两个键 当它是时间范围条件时', () => {
    // 时间范围仍按区间拆键；纯数值列没有数据源时不提供搜索（见下一条）
    const span = buildSearchControl({ ...FIELDS.name, typeName: 'TimeSpan' });
    expect(span.kind).toBe('timeRange');
    expect(span.key).toBe('Name_min');
    expect(span.maxKey).toBe('Name_max');
  });

  it('应该把无数据源的数值列标记为不显示 当字段只有类型信息时', () => {
    expect(buildSearchControl(FIELDS.count).kind).toBe('hidden');
    expect(buildSearchControl({ ...FIELDS.count, dataSource: { '1': '一' } }).kind).toBe('lov');
  });

  it('应该保持单键数组值 当日期与日期时间范围时', () => {
    expect(buildSearchControl(FIELDS.time)).toMatchObject({ kind: 'datetimeRange', key: 'Time', maxKey: null });
    const day = buildSearchControl({ ...FIELDS.time, itemType: 'date' });
    expect(day.kind).toBe('dateRange');
  });

  it('应该按后端 range 项使用显式起止参数', () => {
    const control = buildSearchControl({
      name: 'dtStart',
      displayName: '创建时间',
      typeName: 'DateTime',
      kind: 'range',
      end: 'dtEnd',
      field: 'CreateTime',
    });
    expect(control).toMatchObject({
      kind: 'range',
      key: 'dtStart',
      maxKey: 'dtEnd',
      rangeType: 'datetime',
      span: 2,
    });
  });

  it('应该给是/否与有/无两套固定选项 当布尔与附件存在性条件时', () => {
    expect(buildSearchControl(FIELDS.enable)).toMatchObject({ kind: 'switch', options: BOOLEAN_FILTER_OPTIONS });
    expect(buildSearchControl(FIELDS.avatar)).toMatchObject({ kind: 'fileExists', options: FILE_EXISTS_OPTIONS });
  });

  it('应该用值集码值并把多选占整行 当字段带 lovCode 或 multipleSelect 时', () => {
    expect(buildSearchControl(FIELDS.kind)).toMatchObject({ kind: 'lov', key: 'Kind' });
    expect(buildSearchControl({ ...FIELDS.kind, multiple: true }).kind).toBe('lovMulti');
    expect(buildSearchControl({ ...FIELDS.kind, itemType: 'multipleSelect' }).span).toBe(2);
  });

  it('应该降级成文本框 当 Enum 字段没有码值时', () => {
    // resolveSearchControl 对 typeName==='Enum' 返回 lov，但没有 lovCode 就无从选择
    const control = buildSearchControl({ name: 'Stage', displayName: '阶段', typeName: 'Enum' });
    expect(control.kind).toBe('text');
  });

  it('应该按本地选项渲染 Lov 并数字化键值 当字段带内联字典时', () => {
    const control = buildSearchControl(FIELDS.dict);
    expect(control.kind).toBe('lov');
    expect(control.options).toEqual([
      { label: '小时', value: 1 },
      { label: '班次', value: 2 },
    ]);
  });

  it('应该按本地选项渲染多选 Lov 当内联字典字段声明多选时', () => {
    // 角色组搜索：后端 ItemType=multipleSelect + dataSource，必须给多选，否则只能筛一个角色
    const control = buildSearchControl({
      name: 'RoleID',
      displayName: '角色',
      typeName: 'Int32',
      itemType: 'multipleSelect',
      multiple: true,
      dataSource: { '1': '管理员', '3': '普通用户' },
    });
    expect(control.kind).toBe('lovMulti');
    expect(control.span).toBe(2);
    expect(control.options).toEqual([
      { label: '管理员', value: 1 },
      { label: '普通用户', value: 3 },
    ]);
  });

  it('应该保留非数字字典键原样 当内联字典是名称型时', () => {
    const control = buildSearchControl({
      name: 'Level',
      displayName: '级别',
      typeName: 'String',
      dataSource: { A: '甲', B: '乙' },
    });
    expect(control.options).toEqual([
      { label: '甲', value: 'A' },
      { label: '乙', value: 'B' },
    ]);
  });
});

describe('CubeTable/logic 展开入口判定', () => {
  it('只有超过两个元数据条件时才需要展开入口', () => {
    expect(showSearchToggle(1)).toBe(false);
    expect(showSearchToggle(2)).toBe(false);
    expect(showSearchToggle(6)).toBe(true);
  });

  it('应该不给展开按钮 当没有任何搜索条件时', () => {
    expect(showSearchToggle(0)).toBe(false);
  });
});

describe('CubeTable/logic 收起态已生效条件计数', () => {
  const controls = buildSearchControls([
    { name: 'A', displayName: 'A', typeName: 'String' },
    { name: 'B', displayName: 'B', typeName: 'String' },
    { name: 'C', displayName: 'C', typeName: 'String' },
    { name: 'Count', displayName: '数量', typeName: 'Int32', dataSource: { '0': '零', '1': '一' } },
  ]);

  it('只统计被隐藏且已填写的条件，0 与空串区分正确', () => {
    expect(countActiveHiddenSearch(controls, {})).toBe(0);
    expect(countActiveHiddenSearch(controls, { C: '已填' })).toBe(1);
    expect(countActiveHiddenSearch(controls, { C: '   ', Count: 0 })).toBe(1);
    expect(countActiveHiddenSearch(controls, { A: '可见条件不应计入' })).toBe(0);
  });

  it('日期/时间范围检查结束键，数组区间按非空元素判断', () => {
    const hiddenRange = buildSearchControls([
      { name: 'A', displayName: 'A', typeName: 'String' },
      { name: 'B', displayName: 'B', typeName: 'String' },
      { name: 'DtStart', displayName: '开始', typeName: 'DateTime', kind: 'range', itemType: 'date' },
      { name: 'Date', displayName: '日期', typeName: 'DateTime', itemType: 'date' },
    ]).slice(2);
    expect(countActiveHiddenSearch(hiddenRange, { DtStart: '2026-01-01' }, 0)).toBe(1);
    expect(countActiveHiddenSearch(hiddenRange, { DtStart: '', dtEnd: '2026-01-02' }, 0)).toBe(1);
    expect(countActiveHiddenSearch(hiddenRange, { Date: ['', '2026-01-02'] }, 0)).toBe(1);
    expect(countActiveHiddenSearch(hiddenRange, { Date: ['', ''] }, 0)).toBe(0);
  });
});

describe('CubeTable/logic 工具栏响应', () => {
  it('应该把 [refresh] 解析为刷新 当后端要求刷新列表时', () => {
    expect(parseToolbarResult({ data: { url: '[refresh]' } })).toEqual({
      message: undefined,
      refresh: true,
      url: undefined,
      delay: 0,
    });
    expect(parseToolbarResult({ data: { refresh: true } })).toMatchObject({ refresh: true });
  });

  it('应该解析跳转地址与延迟秒数 当后端要求跳转时', () => {
    expect(parseToolbarResult({ data: { url: '/Admin/Role', time: 2 } })).toEqual({
      message: undefined,
      refresh: false,
      url: '/Admin/Role',
      delay: 2000,
    });
  });

  it('应该优先取顶层 message 并回退 body.message 当后端返回提示时', () => {
    expect(parseToolbarResult({ message: '顶层', data: { message: '内层' } }).message).toBe('顶层');
    expect(parseToolbarResult({ data: { message: '内层' } }).message).toBe('内层');
  });
});

describe('CubeTable/logic 列视图', () => {
  it('应该默认全显示并保留元数据顺序 当未启用设置列时', () => {
    const columns = buildColumnViews([FIELDS.id, FIELDS.name, FIELDS.count]);
    expect(columns.map((c) => c.key)).toEqual(['Id', 'Name', 'Count']);
  });

  it('应该过滤取消勾选的列 当传入列显隐结果时', () => {
    const columns = buildColumnViews([FIELDS.id, FIELDS.name, FIELDS.count], { Name: false });
    expect(columns.map((c) => c.key)).toEqual(['Id', 'Count']);
  });

  it('应该整列去掉主键列 当 showKeyColumn 为 false 时', () => {
    const columns = buildColumnViews([FIELDS.id, FIELDS.name], null, { showKeyColumn: false });
    expect(columns.map((c) => c.key)).toEqual(['Name']);
  });

  it('应该让用户固定覆盖元数据 当传入 fixed 时', () => {
    const columns = buildColumnViews(
      [FIELDS.id, { ...FIELDS.name, fixed: 'left' }, FIELDS.count],
      null,
      { fixed: { Name: '', Count: 'right', Id: 'left' } },
    );
    expect(columns.find((column) => column.key === 'Name')?.fixed).toBeUndefined();
    expect(columns.find((column) => column.key === 'Count')?.fixed).toBe('right');
    expect(columns.map((column) => column.key)).toEqual(['Id', 'Name', 'Count']);
  });

  it('应该按用户列序生成列视图 当传入 order 时', () => {
    const columns = buildColumnViews([FIELDS.id, FIELDS.name, FIELDS.count], null, {
      order: ['Count', 'Name'],
    });
    // 未出现在 order 中的主键列保持原位置（排在已声明列之后）
    expect(columns.map((c) => c.key)).toEqual(['Count', 'Name', 'Id']);
  });

  it('应该按内容撑开列宽 当声明上下限区间时', () => {
    const column = view({ ...FIELDS.name, minWidth: 120, maxWidth: 200 });
    expect(column.tableLayout).toBe('auto');
    expect(column.minWidth).toBe(120);
    expect(column.maxWidth).toBe(200);
  });

  it('应该仍按区间渲染 当上下限相等时', () => {
    const column = view({ ...FIELDS.name, minWidth: 100, maxWidth: 100 });
    expect(column.tableLayout).toBe('auto');
    expect(column.minWidth).toBe(100);
    expect(column.maxWidth).toBe(100);
  });

  it('应该让显式区间优先于控件默认宽度 当日期或布尔列声明区间时', () => {
    const time = view({ ...FIELDS.time, minWidth: 80, maxWidth: 160 });
    expect(time.tableLayout).toBe('auto');
    expect(time.width).toBe(165);
    expect(time.minWidth).toBe(80);
    expect(time.maxWidth).toBe(160);

    const flag = view({ ...FIELDS.enable, minWidth: 84, maxWidth: 104 });
    expect(flag.tableLayout).toBe('auto');
    expect(flag.width).toBe(90);
    expect(flag.minWidth).toBe(84);
    expect(flag.maxWidth).toBe(104);
  });

  it('应该保持日期与布尔列原有定宽 当没有声明区间时', () => {
    expect(view(FIELDS.time)).toMatchObject({ width: 165, tableLayout: 'fixed' });
    expect(view(FIELDS.time).minWidth).toBeUndefined();
    expect(view(FIELDS.enable)).toMatchObject({ width: 90, tableLayout: 'fixed' });
    expect(view(FIELDS.enable).minWidth).toBeUndefined();
  });

  it('应该让显式固定宽度优先于区间 当同时给出 width 与 min/max 时', () => {
    const column = view({ ...FIELDS.name, width: 180, minWidth: 120, maxWidth: 420 });
    expect(column.tableLayout).toBe('fixed');
    expect(column.width).toBe(180);
    expect(column.minWidth).toBeUndefined();
    expect(column.maxWidth).toBeUndefined();
  });

  it('应该把 width=auto 当作自适应列 当未声明区间时', () => {
    const column = view({ ...FIELDS.name, width: 'auto' });
    expect(column.tableLayout).toBe('auto');
    expect(column.minWidth).toBe(120);
    expect(column.maxWidth).toBe(420);
  });

  it('应该只保留现存列并追加新列 当合并历史列序时', () => {
    expect(mergeColumnOrder(['Name', 'Count', 'Enable'], ['count', 'Removed', 'Name'])).toEqual([
      'Count',
      'Name',
      'Enable',
    ]);
  });

  it('应该容忍坏列序并从元数据顺序重建 当解析失败时', () => {
    expect(parseColumnOrder('not-json{')).toBeNull();
    expect(parseColumnOrder('[]')).toBeNull();
    expect(parseColumnOrder('["Count","Name"]')).toEqual(['Count', 'Name']);
    expect(sortByOrder([{ key: 'Name' }, { key: 'Count' }], ['count'], (item) => item.key)).toEqual([
      { key: 'Count' },
      { key: 'Name' },
    ]);
  });

  it('应该按控件类型给宽与对齐 当生成各类列时', () => {
    // 数值优先于主键（与 ListTableContent.columnAlign 同口径）：Int32 主键是右对齐
    expect(view(FIELDS.id)).toMatchObject({ width: 80, align: 'right', isKey: true });
    expect(view({ name: 'Guid', displayName: '标识', typeName: 'Guid', primaryKey: true })).toMatchObject({
      control: 'readonly',
      align: 'center',
    });
    expect(view(FIELDS.count)).toMatchObject({ control: 'number', align: 'right', width: 'auto' });
    expect(view(FIELDS.enable)).toMatchObject({ control: 'boolean', width: 90, align: 'center' });
    expect(view(FIELDS.avatar)).toMatchObject({ control: 'image', width: 100 });
    expect(view(FIELDS.time)).toMatchObject({ control: 'date', width: 165 });
    expect(view({ ...FIELDS.time, itemType: 'date' })).toMatchObject({ width: 120 });
    expect(view(FIELDS.name)).toMatchObject({ control: 'text', align: 'left', width: 'auto' });
  });

  it('应该回退字段名当显示名缺失时', () => {
    expect(view({ name: 'Weird', typeName: 'String' }).label).toBe('Weird');
  });
});

describe('CubeTable/logic 工具栏与表格开关', () => {  it('应该默认开新增导入导出刷新 当后端没给开关时', () => {
    expect(resolveToolbarFlags({})).toEqual({
      add: true,
      advanced: true,
      batchDelete: true,
      importFile: true,
      exportFile: true,
      refresh: true,
      readOnly: false,
    });
  });

  it('应该跟随后端 enableAdd 与 enableSelect 当未显式指定时', () => {
    const flags = resolveToolbarFlags({}, { enableAdd: false, enableSelect: false });
    expect(flags.add).toBe(false);
    expect(flags.batchDelete).toBe(false);
  });

  it('应该让页面意图优先于后端开关 当两侧都给值时', () => {
    expect(resolveToolbarFlags({ add: true }, { enableAdd: false }).add).toBe(true);
  });

  it('应该标出整页只读 当后端 isReadOnly 时', () => {
    expect(resolveToolbarFlags({}, { isReadOnly: true }).readOnly).toBe(true);
  });

  it('应该在无更新和删除权限时收起勾选列', () => {
    expect(resolveGridFlags({}, {}, { update: false, delete: false })).toMatchObject({ selection: false });
  });

  it('应该让勾选列与批量删除同一口径 当 enableSelect 未下发时', () => {
    // 否则会出现「有批量删除按钮却没有勾选框」
    expect(resolveGridFlags({}, {})).toMatchObject({ selection: true, rowActions: true });
    expect(resolveGridFlags({}, { enableSelect: false })).toMatchObject({ selection: false });
  });

  it('应该在只读时仍保留操作列 当未显式指定 rowActions 时', () => {
    // 只读页仍需「查看」入口（MVC 只读列表同样有查看详情），编辑/删除在渲染层按 readOnly 收掉
    expect(resolveGridFlags({}, { isReadOnly: true }).rowActions).toBe(true);
    expect(resolveGridFlags({ rowActions: false }, { isReadOnly: true }).rowActions).toBe(false);
  });

  it('应该默认关索引列与双击编辑 当后端没声明时', () => {
    expect(resolveGridFlags({}, {})).toMatchObject({ indexColumn: false, doubleClickEdit: false });
    expect(resolveGridFlags({}, { enableTableDoubleClick: true }).doubleClickEdit).toBe(true);
    expect(resolveGridFlags({}, { enableTableDoubleClick: false }).doubleClickEdit).toBe(false);
  });

  it('应该只在实体含布尔 Enable 字段时给批量启用/禁用', () => {
    // 对齐 MVC `_List_Toolbar.cshtml`：仅默认批量区 + Boolean Enable 字段才注入
    expect(canBatchEnable([FIELDS.name, FIELDS.enable])).toBe(true);
    expect(canBatchEnable([{ name: 'Enable', displayName: '启用', typeName: 'Int32' }])).toBe(false);
    expect(canBatchEnable([{ name: 'Enabled', displayName: '启用', typeName: 'Boolean' }])).toBe(false);
    expect(canBatchEnable([])).toBe(false);
  });

  it('应该只在改变数据的批量动作后刷新列表 当动作是启停或删除时', () => {
    expect(shouldRefreshAfterBatch('enable')).toBe(true);
    expect(shouldRefreshAfterBatch('disable')).toBe(true);
    expect(shouldRefreshAfterBatch('delete')).toBe(true);
    expect(shouldRefreshAfterBatch('export')).toBe(false);
  });

  it('应该优先用后端提示、没有时用词表兜底 当展示批量结果时', () => {
    expect(batchResultText('已更新 3 行', '操作成功')).toBe('已更新 3 行');
    expect(batchResultText('   ', '操作成功')).toBe('操作成功');
    expect(batchResultText(undefined, '操作成功')).toBe('操作成功');
  });
});

describe('CubeTable/logic 操作列自适应与收起', () => {
  it.each([
    [1, false, 80],
    [2, false, 144],
    [3, false, 208],
    [4, true, 272],
  ])('应该按个数撑宽并标收起 当动作数为 %i 时', (count, folded, width) => {
    expect(layoutRowActions(count)).toEqual({ folded, width });
  });

  it('应该按 3 个直显 + 1 个「更多」封顶宽度 当动作数超过 3 时', () => {
    // 5 个和 8 个同宽：后加的动作一律进「更多」，不再撑宽列
    expect(layoutRowActions(5)).toEqual({ folded: true, width: 272 });
    expect(layoutRowActions(8).width).toBe(layoutRowActions(5).width);
  });

  it('应该按按钮文案撑宽 当不同语言下文案长度不同时', () => {
    // 固定 56px 单元宽会把 Delete / Löschen 挤成「删除…」，按文案估算才够放
    const zh = layoutRowActions(3, ['查看', '编辑', '删除']);
    const en = layoutRowActions(3, ['View', 'Edit', 'Delete']);
    const de = layoutRowActions(3, ['Ansehen', 'Bearbeiten', 'Löschen']);

    expect(zh.width).toBeGreaterThan(208);
    expect(en.width).toBeGreaterThan(zh.width);
    expect(de.width).toBeGreaterThan(en.width);
    // 收起时最后一个位置是「更多」，文案一并参与估算
    expect(layoutRowActions(6, ['查看', '编辑', '删除', '更多']).folded).toBe(true);
  });

  it('应该按一个单元保底 当动作数为 0 时', () => {
    // 空列表也要给操作列一个稳定宽度，不能退化成 0 宽把表头挤变形
    expect(layoutRowActions(0).width).toBe(80);
  });

  it('应该最多 3 个全部直接显示 当未超过收起阈值时', () => {
    const items = ['a', 'b', 'c'];
    expect(splitRowActions(items)).toEqual({ direct: items, overflow: [] });
  });

  it('应该前 3 个直接显示、其余收进更多 当有 4 个动作时', () => {
    const items = ['a', 'b', 'c', 'd'];
    expect(splitRowActions(items)).toEqual({ direct: ['a', 'b', 'c'], overflow: ['d'] });
  });

  it('应该前 3 个直接显示、其余收进更多 当有 5 个动作时', () => {
    const items = ['a', 'b', 'c', 'd', 'e'];
    expect(splitRowActions(items)).toEqual({ direct: ['a', 'b', 'c'], overflow: ['d', 'e'] });
  });
});

describe('CubeTable/logic 按实测宽度定操作列宽', () => {
  it('应该用实测按钮宽度加内边距与间距 当量到两个按钮时', () => {
    // 24 padding + 4 frame + 58 + 8 gap + 58
    expect(layoutMeasuredActions([58, 58])).toEqual({ folded: false, width: 152 });
  });

  it('应该把实测宽度向上取整并加一个像素余量 当按钮宽度带小数时', () => {
    expect(layoutMeasuredActions([57.4]).width).toBe(86);
  });

  it('应该按 3 直显 + 实测的「更多」宽度封顶 当量到超过 3 个动作时', () => {
    // 4 个按钮只直显前 3 个，第 4 个位置换成实测 66px 的「更多」
    expect(layoutMeasuredActions([58, 58, 58, 58], 66)).toEqual({ folded: true, width: 292 });
  });

  it('应该按估算宽度补「更多」 当未量到「更多」时', () => {
    expect(layoutMeasuredActions([58, 58, 58, 58])).toEqual({ folded: true, width: 282 });
  });

  it('应该回落到按个数估算 当宽度全都量不到时', () => {
    // jsdom 里 getBoundingClientRect 恒为 0：不能把列宽定成 0
    expect(layoutMeasuredActions([0, 0])).toEqual(layoutRowActions(2));
    expect(layoutMeasuredActions([])).toEqual(layoutRowActions(0));
  });
});

describe('CubeTable/logic 弹窗分档', () => {
  it.each([
    [5, '700px', 2],
    [12, '860px', 2],
    [20, '960px', 3],
  ])('应该按字段数给宽与列数 当字段数为 %i 时', (count, width, columns) => {
    expect(dialogShapeFor(count)).toEqual({ width, columns });
  });
});

describe('CubeTable/logic 单元格渲染', () => {
  it('应该翻译值集并用顿号连接 当值集列有码值时', () => {
    const column = view(FIELDS.kind);
    const options = { lovLabel: (_code: string, value: unknown) => `类型${value}` };
    expect(cellText(column, '1', options)).toBe('类型1');
    expect(cellText(column, '1,2', options)).toBe('类型1、类型2');
    expect(cellParts(column, '[1,2]', options)).toEqual(['类型1', '类型2']);
  });

  it('应该原样连接多值 当值集列没有 lovCode 时', () => {
    // itemType=singleSelect → 值集列，但后端没给 lovCode：只做拆分，不查标签
    const noCode: FieldMeta = { name: 'Tag', displayName: '标签', typeName: 'String', itemType: 'singleSelect' };
    expect(cellParts(view(noCode), 'a,b')).toEqual(['a', 'b']);
    // 普通文本列不拆分，逗号是内容本身
    expect(cellParts(view(FIELDS.name), 'a,b')).toEqual(['a,b']);
  });

  it('应该归一日期时间与只取日期 当列是日期类时', () => {
    expect(cellText(view(FIELDS.time), '2026-10-19T08:30:00')).toBe('2026-10-19 08:30:00');
    expect(cellText(view({ ...FIELDS.time, itemType: 'date' }), '2026-10-19T08:30:00')).toBe('2026-10-19');
    expect(cellText(view({ ...FIELDS.time, typeName: 'TimeSpan', itemType: 'time' }), '08:30')).toBe('08:30:00');
  });

  it('应该显示是否而不是强转布尔 当布尔列取值时', () => {
    // Boolean('false') === true 是经典坑：字符串必须显式比较
    expect(cellText(view(FIELDS.enable), 'false')).toBe('No');
    expect(cellText(view(FIELDS.enable), true)).toBe('Yes');
    expect(cellText(view(FIELDS.enable), 1)).toBe('Yes');
    expect(cellBoolean('0')).toBe(false);
    expect(cellBoolean(2)).toBe(true);
  });

  it('应该只在 Enable 列可编辑时给出可点击开关 当页面可写时', () => {
    // 行内开关只改 Enable，其它布尔列保持只读，避免误以为整行可随意改
    expect(shouldRenderInlineSwitch({ fieldName: 'Enable' })).toBe(true);
    expect(shouldRenderInlineSwitch({ fieldName: 'Recommended' })).toBe(false);
    expect(canToggleEnable({ control: 'boolean', fieldName: 'Enable', key: 12 })).toBe(true);
    expect(canToggleEnable({ control: 'text', fieldName: 'Enable', key: 12 })).toBe(false);
    expect(canToggleEnable({ control: 'boolean', fieldName: 'Enabled', key: 12 })).toBe(false);
  });

  it('应该让只读、无修改权限或缺主键的行不给点击 当不满足条件时', () => {
    expect(shouldRenderInlineSwitch({ fieldName: 'Enable', readOnly: true })).toBe(false);
    expect(shouldRenderInlineSwitch({ fieldName: 'Enable', canUpdate: false })).toBe(false);
    expect(canToggleEnable({ control: 'boolean', fieldName: 'Enable', key: undefined })).toBe(false);
    expect(canToggleEnable({ control: 'boolean', fieldName: 'Enable', key: 12, readOnly: true })).toBe(false);
    expect(canToggleEnable({ control: 'boolean', fieldName: 'Enable', key: 12, canUpdate: false })).toBe(false);
  });

  it('应该保留完整文本并交给 CSS 省略 当列是 Json 或富文本时', () => {
    const long = 'x'.repeat(60);
    expect(cellText(view(FIELDS.payload), long)).toBe(long);
    expect(cellText(view(FIELDS.payload), long).endsWith('…')).toBe(false);
    expect(isExpandableCell(view(FIELDS.payload).control)).toBe(true);
  });

  it('应该把空值判成无片段而不是字符串 null 当单元格为空时', () => {
    for (const raw of [null, undefined, '']) {
      expect(cellParts(view(FIELDS.name), raw)).toEqual([]);
      expect(cellText(view(FIELDS.name), raw)).toBe('');
    }
    // 0 与 false 是有效值，必须显示出来
    expect(cellParts(view(FIELDS.count), 0)).toEqual(['0']);
  });

  it('应该按后端 stat 生成统计行文案 当列表带汇总实体时', () => {
    const stat = { Id: 0, Name: '合计名称', Count: 12, Time: '2026-10-19 08:30:00', Enable: true };
    // 主键列显示「合计」，日期/布尔/外键列留空，其余列照常格式化
    expect(statCellText(view(FIELDS.id), stat, '合计')).toBe('合计');
    expect(statCellText(view(FIELDS.count), stat, '合计')).toBe('12');
    expect(statCellText(view(FIELDS.time), stat, '合计')).toBe('');
    expect(statCellText(view(FIELDS.enable), stat, '合计')).toBe('');
    expect(statCellText(view({ name: 'UserId', displayName: '用户', typeName: 'Int32' }), stat, '合计')).toBe('');
    // 没有汇总实体时整行不渲染文案
    expect(statCellText(view(FIELDS.count), null, '合计')).toBe('');
  });

  it('应该按后端字典显示文案 当列是枚举字段时', () => {    // 后端对枚举字段下发 dataSource（键为字符串形式的值），前端不再维护枚举映射表
    const kindEnum: FieldMeta = {
      name: 'Kind',
      displayName: '种类',
      typeName: 'ParameterKinds',
      dataSource: { '0': '普通', '21': '列表' },
    };
    expect(cellText(view(kindEnum), 21)).toBe('列表');
    expect(cellText(view(kindEnum), '0')).toBe('普通');
    // 字典里没有的值不假装有文案，回落到原值
    expect(cellText(view(kindEnum), 99)).toBe('99');
    expect(dictLabel(kindEnum, 21)).toBe('列表');
    expect(dictLabel(kindEnum, 99)).toBe('');
    expect(dictLabel(FIELDS.name, 'x')).toBe('');
  });

  it('应该只在展示层把性别未知归为空值 当字段是 SexKinds 时', () => {
    const sex: FieldMeta = {
      name: 'Sex',
      displayName: '性别',
      typeName: 'SexKinds',
      dataSource: { '0': '未知', '1': '男', '2': '女' },
    };
    expect(isDisplayBlankCell(sex, 0)).toBe(true);
    expect(isDisplayBlankCell(sex, '0')).toBe(true);
    expect(isDisplayBlankCell(sex, 1)).toBe(false);
    expect(cellText(view(sex), 0)).toBe('');
    expect(cellText(view(sex), '0')).toBe('');
    expect(cellParts(view(sex), 0)).toEqual([]);
    expect(cellText(view(sex), 1)).toBe('男');
    // 字典保持原值，筛选与表单仍能拿到“未知”
    expect(dictLabel(sex, 0)).toBe('未知');
    // 其他同样带“未知”字典值的字段不应被误伤
    const other: FieldMeta = { ...sex, name: 'Source', typeName: 'String' };
    expect(isDisplayBlankCell(other, 0)).toBe(false);
    expect(cellText(view(other), 0)).toBe('未知');
  });

  it('应该只给纯文本类列开溢出提示 当列形态各异时', () => {
    expect(isOverflowTooltipCell(view(FIELDS.name).control)).toBe(true);
    expect(isOverflowTooltipCell(view(FIELDS.count).control)).toBe(true);
    expect(isOverflowTooltipCell(view(FIELDS.avatar).control)).toBe(false);
    expect(isOverflowTooltipCell(view(FIELDS.enable).control)).toBe(false);
  });

  it('应该让字段显式声明覆盖溢出提示默认 当自定义插槽自带提示时', () => {
    // 未声明：按 control 默认（text 开）
    expect(shouldShowOverflowTooltip(view(FIELDS.name))).toBe(true);
    // 显式 false：文本列也关（字典参数 Value/LongValue 插槽自带 el-tooltip，防双气泡叠加）
    expect(shouldShowOverflowTooltip(view({ ...FIELDS.name, overflowTooltip: false }))).toBe(false);
    // 显式 true：非文本列也可开
    expect(shouldShowOverflowTooltip(view({ ...FIELDS.enable, overflowTooltip: true }))).toBe(true);
  });

  it('应该折叠空白后截断 当摘要富文本时', () => {
    expect(truncate('a\n\n b')).toBe('a b');
    expect(truncate('')).toBe('');
  });

  it('应该把三种外形都归一成字符串数组 当值集多值下发时', () => {
    expect(normalizeMulti(['1', 2])).toEqual(['1', '2']);
    expect(normalizeMulti('[1,2]')).toEqual(['1', '2']);
    expect(normalizeMulti(' 1 , 2 ')).toEqual(['1', '2']);
    expect(normalizeMulti('[坏 JSON')).toEqual(['[坏 JSON']);
    expect(normalizeMulti(3)).toEqual(['3']);
    expect(normalizeMulti('')).toEqual([]);
  });
});

describe('CubeTable/logic 存储键', () => {
  it('应该按实体前缀分桶 当生成列显隐存储键时', () => {
    expect(defaultColumnsStorageKey('/api/Equipments/Equipment')).toBe(
      'cube-table:columns:/api/Equipments/Equipment',
    );
  });
});
describe('工具栏按钮参数组装', () => {
  it('include 含 keys 时提交选中行主键（逗号拼接，与批量删除一致）', () => {
    const payload = buildToolbarPayload({
      include: ['keys'],
      selected: [{ Id: 1 }, { Id: 2 }],
      keyField: 'Id',
      query: {},
    });
    expect(payload).toEqual({ keys: '1,2' });
  });

  it('未选中时不提交 keys，避免后端拿到空串误判', () => {
    const payload = buildToolbarPayload({ include: ['keys'], selected: [], keyField: 'Id', query: {} });
    expect(payload).toEqual({});
  });

  it('其它名称取当前查询值，空值跳过', () => {
    const payload = buildToolbarPayload({
      include: ['ds', 'sourceType', 'dtStart'],
      selected: [],
      keyField: 'Id',
      query: { ds: '20250101', sourceType: 2, dtStart: '' },
    });
    expect(payload).toEqual({ ds: '20250101', sourceType: 2 });
  });

  it('数组查询值按逗号拼接', () => {
    const payload = buildToolbarPayload({
      include: ['status'],
      selected: [],
      keyField: 'Id',
      query: { status: [1, 2] },
    });
    expect(payload).toEqual({ status: '1,2' });
  });

  it('主键字段取自元数据，缺省 id', () => {
    expect(toolbarKeyField([{ name: 'Code', typeName: 'String' }, { name: 'Id', typeName: 'Int32', primaryKey: true }])).toBe('Id');
    expect(toolbarKeyField([])).toBe('id');
  });

  it('选中行主键大小写不一致时仍能取值', () => {
    const payload = buildToolbarPayload({
      include: ['keys'],
      selected: [{ ID: 7 }, { id: 8 }],
      keyField: 'Id',
      query: {},
    });
    expect(payload).toEqual({ keys: '7,8' });
  });

  it('link 的查询串携带关键字与搜索模型', () => {
    const qs = toolbarQueryString('abc', { ds: '20250101', status: undefined, tags: ['a', 'b'] });
    expect(qs).toContain('q=abc');
    expect(qs).toContain('ds=20250101');
    expect(qs).toContain('tags=a%2Cb');
    expect(qs).not.toContain('status');
  });
});

describe('CubeTable/logic 列表呈现属性', () => {
  it('列头应优先使用后端 header', () => {
    expect(fieldHeader({ name: 'OrderNo', displayName: '订单号', header: '单号', typeName: 'String' })).toBe('单号');
    expect(fieldHeader({ name: 'OrderNo', displayName: '订单号', typeName: 'String' })).toBe('订单号');
    expect(fieldHeader({ name: 'OrderNo', typeName: 'String' })).toBe('OrderNo');
  });

  it('应识别后端 TextAligns 数值与常见字符串', () => {
    expect(normalizeTextAlign(1)).toBe('left');
    expect(normalizeTextAlign(2)).toBe('center');
    expect(normalizeTextAlign(3)).toBe('right');
    expect(normalizeTextAlign('text-center')).toBe('center');
    expect(normalizeTextAlign(0)).toBeUndefined();
    expect(normalizeTextAlign(5)).toBeUndefined();
  });

  it('列视图应采用 header 与 textAlign', () => {
    const column = view({ ...FIELDS.name, header: '客户名', textAlign: 2 });
    expect(column.label).toBe('客户名');
    expect(column.align).toBe('center');
  });

  it('valueField 有值时优先，空值回退本字段', () => {
    const column = view({ ...FIELDS.name, valueField: 'NickName' });
    expect(cellRawValue({ Name: '张三', NickName: '小三' }, column)).toBe('小三');
    expect(cellRawValue({ Name: '张三', NickName: '' }, column)).toBe('张三');
    expect(cellRawValue({ name: '李四' }, column)).toBe('李四');
  });

  it('链接模板应替换行字段、多级路径与页面参数', () => {
    const url = applyLinkTemplate(
      '/School/StudentDetail?studentId={Id}&org={Parent.Name}&page={page:pageIndex}',
      { Id: 7, Parent: { Name: '一班' } },
      { pageIndex: 3 },
    );
    expect(url).toBe('/School/StudentDetail?studentId=7&org=一班&page=3');
  });

  it('链接与提示文字应走同一套占位符', () => {
    const column = view({
      ...FIELDS.name,
      url: '/Detail?Id={Id}',
      title: '查看 {Name}',
      headerTitle: '查看 {Name}',
    });
    const row = { Id: 9, Name: '泵体' };
    expect(cellLinkUrl(column, row)).toBe('/Detail?Id=9');
    expect(cellTitle(column, row)).toBe('查看 泵体');
  });

  it('text 模板优先于原始值，不再按字符数截断', () => {
    const column = view({ ...FIELDS.name, text: '打开{Name}', maxWidth: 4 });
    expect(cellText(column, '原值', { row: { Name: '设备档案' } })).toBe('打开设备档案');
  });

  it('链接模板只在存在有效行值时可用', () => {
    expect(linkTemplateHasValue('/Detail?id={Id}', { Id: 1 })).toBe(true);
    expect(linkTemplateHasValue('/Detail?id={Id}', { Id: null })).toBe(false);
    expect(linkTemplateHasValue('/Detail/{TraceId}', { TraceId: '' })).toBe(false);
    expect(linkTemplateHasValue('/Map', {})).toBe(true);
  });

  it('percent 按比例乘 100 并按描述单位缩放', () => {
    const field: FieldMeta = { name: 'Rate', typeName: 'Double', itemType: 'percent', scale: 2 };
    // 与 MVC "p{scale-2}" 同口径：scale=2 → 0 位小数
    expect(formatPercentCell(field, 0.1234)).toBe('12%');
    // 描述中的“百分之一”表示存储值为百分比数的 1/100
    expect(formatPercentCell({ ...field, description: '百分之一' }, 12.34)).toBe('12.34%');
  });

  it('money 默认两位小数并带千分位', () => {
    const field: FieldMeta = { name: 'Amount', typeName: 'Decimal', itemType: 'money' };
    expect(formatMoneyCell(field, 1234.5)).toBe('¥1,234.50');
  });

  it('decimal(p,s) 按声明位数补零', () => {
    const field: FieldMeta = { name: 'Price', typeName: 'Decimal', itemType: 'decimal(18,3)' };
    expect(formatDecimalCell(field, 12.3)).toBe('12.300');
  });

  it('TimeSpan 按默认格式与描述单位换算', () => {
    const seconds: FieldMeta = { name: 'OnlineTime', typeName: 'Int32', itemType: 'TimeSpan' };
    expect(formatTimeSpanCell(seconds, 3725)).toBe('01:02:05');
    expect(formatTimeSpanCell(seconds, 90061)).toBe('1.01:01:01');
    // 描述里的“毫秒”表示存储值为毫秒
    expect(formatTimeSpanCell({ ...seconds, description: '耗时（毫秒）' }, 1500)).toBe('00:00:01.5');
    // 描述里的“小时”表示存储值为小时数
    expect(formatTimeSpanCell({ ...seconds, description: '时长（小时）' }, 2)).toBe('02:00:00');
  });

  it('TimeSpan:<格式> 支持自定义格式与引号字面量', () => {
    const field: FieldMeta = {
      name: 'OnlineTime',
      typeName: 'Int32',
      itemType: "TimeSpan:d'.'hh':'mm':'ss",
    };
    expect(formatTimeSpanCell(field, 3725)).toBe('0.01:02:05');
  });

  it('Time/Time:<格式> 把 Unix 秒转为本地时间', () => {
    const stamp = Date.UTC(2026, 0, 2, 3, 4, 5) / 1000;
    const plain: FieldMeta = { name: 'CreateTime', typeName: 'Int64', itemType: 'Time' };
    expect(formatTimeStampCell(plain, stamp)).toMatch(/^2026-01-0[1-3] \d{2}:\d{2}:\d{2}$/);

    const custom: FieldMeta = { name: 'CreateTime', typeName: 'Int64', itemType: 'Time:yyyy/MM/dd' };
    expect(formatTimeStampCell(custom, stamp)).toMatch(/^2026\/01\/0[1-3]$/);
  });

  it('time / time-<格式> 格式化日期列，MinValue 留空', () => {
    const full: FieldMeta = { name: 'CreateTime', typeName: 'DateTime', itemType: 'time' };
    expect(formatTimeItemCell(full, '2026-01-02T03:04:05')).toMatch(/^2026-01-02 03:04:05$/);

    const custom: FieldMeta = { name: 'CreateTime', typeName: 'DateTime', itemType: 'time-yyyy年MM月dd日' };
    expect(formatTimeItemCell(custom, '2026-01-02T03:04:05')).toBe('2026年01月02日');

    // 后端 DateTime.MinValue 表示未填写，列表留空
    expect(formatTimeItemCell(full, '0001-01-01T00:00:00')).toBe('');
    expect(formatTimeItemCell(full, '0001-01-01 00:00:00')).toBe('');
  });

  it('Time 时间戳 0 视为未填写', () => {
    const plain: FieldMeta = { name: 'CreateTime', typeName: 'Int64', itemType: 'Time' };
    expect(formatTimeStampCell(plain, 0)).toBe('');
  });

  it('GMK 按 1024 进制转人类可读', () => {
    expect(formatGmkCell(0)).toBe('0');
    expect(formatGmkCell(1023)).toBe('1,023');
    expect(formatGmkCell(1024)).toBe('1.00K');
    expect(formatGmkCell(1024 * 1024 * 3.5)).toBe('3.50M');
    expect(formatGmkCell(1024 * 1024 * 1024)).toBe('1.00G');
  });

  it('.NET 日期格式串转换覆盖常用 token', () => {
    const date = new Date(2026, 0, 2, 15, 4, 5);
    expect(formatDotNetDate(date, 'yyyy-MM-dd HH:mm:ss')).toBe('2026-01-02 15:04:05');
    expect(formatDotNetDate(date, 'yy/M/d h:mm tt')).toBe('26/1/2 3:04 PM');
  });
});
