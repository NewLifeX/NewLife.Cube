/**
 * `core/engine/logic.ts` 纯函数单测
 *
 * 覆盖：空值过滤口径、分页与查询参数拼装、导出扩展名、导入结果解析、
 * 列显隐合并、主键容错、整行回传清洗、日期显示格式化、必填判定。
 *
 * 运行：pnpm test:unit core/engine/__tests__/logic.spec.ts
 */
import { describe, expect, it } from 'vitest';
import {
  buildExportParams,
  buildQueryParams,
  cleanRowForUpdate,
  dateStamp,
  DEFAULT_PAGE_INDEX,
  DEFAULT_PAGE_SIZE,
  defaultColumnVisibility,
  dropEmptyParams,
  entityNameFromPrefix,
  extractImportRows,
  findMissingRequiredField,
  formatCellDateTime,
  hasActiveSearch,
  inferBlobExtension,
  isBlankCell,
  isZeroRowImport,
  joinMultiParams,
  lockQueryParams,
  mergeColumnVisibility,
  parseColumnVisibility,
  mergeQueryFilters,
  normalizePageIndex,
  parseImportResult,
  readImportFailures,
  shouldShowImportDetail,
  primaryKeyFromFields,
  shouldResetPageForQuery,
  resolveRowId,
  withPagination,
  buildDownloadName,
} from '../../engine/logic';
import type { FieldMeta } from '../../types/field';

const str = (name: string, displayName?: string, extra: Partial<FieldMeta> = {}): FieldMeta => ({
  name,
  displayName: displayName ?? name,
  typeName: 'String',
  ...extra,
});

describe('engine/logic 空值过滤', () => {
  it('应该丢弃 undefined/null/空串 当筛选条件未填时', () => {
    expect(
      dropEmptyParams({ a: undefined, b: null, c: '', d: 'x', e: [], f: {} }),
    ).toEqual({ d: 'x', e: [], f: {} });
  });

  it('应该保留 0 与 false 当数值/布尔条件为假值时', () => {
    // 这是后端筛选最容易踩的坑：把 0/false 当「没填」丢掉，就永远查不出「数值=0」「布尔=否」
    expect(dropEmptyParams({ count: 0, enable: false })).toEqual({ count: 0, enable: false });
  });

  it('应该把关键字并成 q 且不包含分页参数 当拼装查询条件时', () => {
    const params = buildQueryParams({ keyword: '  abc  ', filters: { Name: 'x', Empty: '' } });
    expect(params).toEqual({ q: 'abc', Name: 'x' });
    expect(params).not.toHaveProperty('pageIndex');
  });

  it('应该忽略关键字 当引擎关闭 keyword 时', () => {
    expect(buildQueryParams({ keyword: 'abc', keywordEnabled: false })).toEqual({});
  });

  it('应该带上 format 与当前筛选 当拼装导出参数时', () => {
    expect(buildExportParams({ format: 'csv', keyword: 'k', filters: { Kind: 2 } })).toEqual({
      format: 'csv',
      q: 'k',
      Kind: 2,
    });
  });

  it('应该在同一列表更换查询时回到第 1 页', () => {
    expect(shouldResetPageForQuery('/Admin/User?q=a', '/Admin/User?status=1')).toBe(true);
    expect(shouldResetPageForQuery('/Admin/User?q=a', '/Admin/Role?q=a')).toBe(false);
    expect(shouldResetPageForQuery('/Admin/User?token=old', '/Admin/User?token=new')).toBe(false);
    expect(shouldResetPageForQuery('/Admin/User?q=a', '/Admin/User?q=a#row')).toBe(false);
    expect(shouldResetPageForQuery('/Admin/User?q=a#old', '/Admin/User?status=1#new')).toBe(true);
    expect(shouldResetPageForQuery(undefined, '/Admin/User?q=a')).toBe(false);
  });

  it('应该只把非默认分页写入参数 当调用 withPagination 时', () => {
    expect({ DEFAULT_PAGE_INDEX, DEFAULT_PAGE_SIZE }).toEqual({ DEFAULT_PAGE_INDEX: 1, DEFAULT_PAGE_SIZE: 20 });
    expect(withPagination({ q: 'k' }, 3, 50)).toEqual({ q: 'k', pageIndex: 3, pageSize: 50 });
    expect(withPagination({ q: 'k' }, 1, 20)).toEqual({ q: 'k' });
    expect(withPagination({ q: 'k' }, 0, 20)).toEqual({ q: 'k' });
    expect(withPagination({ q: 'k' }, 1, 50)).toEqual({ q: 'k', pageSize: 50 });
    expect(withPagination({ q: 'k' }, 2, 20)).toEqual({ q: 'k', pageIndex: 2 });
  });

  it('应该把小于等于 1 或非法页码统一为第一页 当规范化页码时', () => {
    expect(normalizePageIndex(0)).toBe(1);
    expect(normalizePageIndex(-3)).toBe(1);
    expect(normalizePageIndex(Number.NaN)).toBe(1);
    expect(normalizePageIndex(1.9)).toBe(1);
    expect(normalizePageIndex(2.9)).toBe(2);
  });

  it('应该把多选值转成逗号串并按字段名忽略大小写 当拼装查询参数时', () => {
    const params = buildQueryParams({
      filters: { roleId: [5, 6], departmentId: [], Name: '小牧' },
      multiKeys: ['RoleId', 'DepartmentId'],
    });
    expect(params).toEqual({ roleId: '5,6', Name: '小牧' });
    expect(joinMultiParams({ roleid: [1, 2] }, ['RoleId'])).toEqual({ roleid: '1,2' });
  });

  it('应该识别有效查询条件 当关键字或筛选有值时', () => {
    expect(hasActiveSearch('abc', {})).toBe(true);
    expect(hasActiveSearch('  ', { Name: 'x' })).toBe(true);
    expect(hasActiveSearch('', { Count: 0 })).toBe(true);
    expect(hasActiveSearch('', { Enable: false })).toBe(true);
    expect(hasActiveSearch('', { Tags: ['a'] })).toBe(true);
  });

  it('应该把空值视为无查询条件 当关键字与筛选都为空时', () => {
    expect(hasActiveSearch('', {})).toBe(false);
    expect(hasActiveSearch('  ', {})).toBe(false);
    expect(hasActiveSearch('', { Name: '', Tags: [] })).toBe(false);
  });
});

describe('engine/logic 文件下载', () => {
  it.each([
    ['application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', '.xlsx'],
    ['application/vnd.ms-excel', '.xlsx'],
    ['text/csv', '.csv'],
    ['application/json', '.json'],
    ['application/xml', '.xml'],
    ['application/zip', '.zip'],
    ['application/gzip', '.gz'],
    ['', '.xlsx'],
    [undefined, '.xlsx'],
  ])('应该识别 %s 为 %s 当推断导出扩展名时', (type, ext) => {
    expect(inferBlobExtension(type)).toBe(ext);
  });

  it('应该取最后一段路径 当从实体前缀推业务名时', () => {
    expect(entityNameFromPrefix('/api/Equipments/Equipment')).toBe('Equipment');
    expect(entityNameFromPrefix('')).toBe('export');
  });

  it('应该拼出带时间戳的文件名 当生成下载名时', () => {
    expect(buildDownloadName('Equipment', '20261019083000', '.xlsx')).toBe(
      'Equipment_20261019083000.xlsx',
    );
  });

  it('应该输出 yyyyMMddHHmmss 当用固定时钟生成时间戳时', () => {
    expect(dateStamp(new Date(2026, 9, 19, 8, 3, 7))).toBe('20261019080307');
  });
});

describe('engine/logic 导入结果', () => {
  it('应该判定为 0 行 当后端文案是外层「共0行」或内层「成功[0]行」时', () => {
    expect(isZeroRowImport('导入[点检项目.xlsx] 共0行')).toBe(true);
    expect(isZeroRowImport('导入[a.csv]，共[10]行，成功[0]行，1行无效！')).toBe(true);
  });

  it('应该不判定为 0 行 当确有落库行数时', () => {
    expect(isZeroRowImport('导入[a.xlsx] 共3行')).toBe(false);
    expect(isZeroRowImport('导入[a.csv]，共[10]行，成功[9]行')).toBe(false);
    expect(isZeroRowImport(undefined)).toBe(false);
  });

  it('应该优先解析「成功[N]行」再退到「共N行」当提取行数时', () => {
    expect(extractImportRows('共[10]行，成功[3]行')).toBe(3);
    expect(extractImportRows('导入[x.xlsx] 共7行')).toBe(7);
    expect(extractImportRows('导入完成')).toBe(null);
  });

  it('应该合并下钻条件并去掉大小写重复键 当搜索条件覆盖 URL 时', () => {
    expect(mergeQueryFilters({ tenantId: 5, q: 'a' }, { TenantId: 8, Name: '' })).toEqual({
      TenantId: 8,
      q: 'a',
    });
    expect(mergeQueryFilters({ tenantId: 5 }, { Name: 'x' })).toEqual({ tenantId: 5, Name: 'x' });
  });

  it('固定 URL 范围覆盖同名输入及大小写变体，仍允许关键词搜索', () => {
    expect(lockQueryParams({ Name: '草稿', userId: 9, q: '保留' }, { userId: '2', q: '不能固定' }))
      .toEqual({ Name: '草稿', q: '保留', userId: '2' });
    expect(lockQueryParams({ userId: 9, Name: '草稿' }, { userId: '2' }))
      .toEqual({ Name: '草稿', userId: '2' });
  });

  it('应该抽出失败行 当导入响应带 errors 或分行原因时', () => {
    expect(readImportFailures({ data: { errors: [{ row: 2, message: '空名称' }] } })).toEqual([
      { row: 2, message: '空名称' },
    ]);
    expect(shouldShowImportDetail([{ row: 2, message: '空名称' }])).toBe(true);
    expect(readImportFailures({ message: '表头不匹配' })).toEqual([]);
  });

  it('应该按 code===0 判定成功并保留原始文案 当解析导入响应时', () => {
    expect(parseImportResult({ code: 0, message: '导入[x] 共0行' })).toMatchObject({
      ok: true,
      rows: 0,
    });
    expect(parseImportResult({ code: -1, message: '表头不匹配' })).toMatchObject({
      ok: false,
      message: '表头不匹配',
    });
  });
});

describe('engine/logic 列显隐', () => {
  const columns = [
    { key: 'code', label: '编号' },
    { key: 'name', label: '名称' },
  ];

  it('应该默认全显示 当没有历史配置时', () => {
    expect(defaultColumnVisibility(columns)).toEqual({ code: true, name: true });
    expect(mergeColumnVisibility(columns, null)).toEqual({ code: true, name: true });
  });

  it('应该只接受布尔值并丢弃未知键 当合并历史配置时', () => {
    expect(mergeColumnVisibility(columns, { code: false, name: 'yes', extra: true })).toEqual({
      code: false,
      name: true,
    });
  });

  it('应该对新增列默认显示 当历史配置里没有该列时', () => {
    expect(mergeColumnVisibility([...columns, { key: 'kind', label: '类型' }], { code: false })).toEqual({
      code: false,
      name: true,
      kind: true,
    });
  });

  it.each([
    ['not-json', null],
    ['', null],
    ['[1,2]', null],
    ['{"code":false}', { code: false }],
  ])('应该把坏数据退回默认值 当解析 localStorage 原文 %s 时', (raw, expected) => {
    expect(parseColumnVisibility(raw)).toEqual(expected);
  });
});

describe('engine/logic 主键与回传载荷', () => {
  it('应该按元数据主键取值并容错大小写 当行数据键名不一致时', () => {
    expect(resolveRowId({ ID: 7 }, 'Id')).toBe(7);
    expect(resolveRowId({ id: 'x' })).toBe('x');
    expect(resolveRowId({ Name: 'a' })).toBeUndefined();
    // 0 是合法主键，不能被当成「没填」
    expect(resolveRowId({ id: 0 })).toBe(0);
  });

  it('应该取 primaryKey 字段名 当推导主键口径时', () => {
    expect(primaryKeyFromFields([{ name: 'Name' }, { name: 'EquipmentId', primaryKey: true }])).toBe(
      'EquipmentId',
    );
    expect(primaryKeyFromFields([{ name: 'Name' }])).toBe('id');
  });

  it('应该剔除与 camelCase 同名的 PascalCase 别名键 当清洗整行回传载荷时', () => {
    // 后端回包同时带 enable:true 与 Enable:1，PUT 时后出现的 PascalCase 会反向覆盖目标值，
    // 导致「接口返回成功但库里没变」的静默失败
    expect(cleanRowForUpdate({ enable: false, Enable: 1, name: 'a', Remark: 'r' })).toEqual({
      enable: false,
      name: 'a',
      Remark: 'r',
    });
  });

  it('缩写字面量别名键也能识别 当清洗整行回传载荷时', () => {
    // AISwitch/SQLPath 这类首部连续大写的字段，别名键不是简单翻转首字母
    expect(
      cleanRowForUpdate({ aiSwitch: true, AISwitch: false, sqlPath: 'a', SQLPath: 'b', Name: 'n' }),
    ).toEqual({ aiSwitch: true, sqlPath: 'a', Name: 'n' });
  });
});

describe('engine/logic 单元格格式化', () => {
  it('应该按模式切片 当渲染日期/日期时间/时间时', () => {
    expect(formatCellDateTime('2026-10-19T08:30:00', 'date')).toBe('2026-10-19');
    expect(formatCellDateTime('2026-10-19T08:30:00', 'datetime')).toBe('2026-10-19 08:30:00');
    expect(formatCellDateTime('2026-10-19T08:30', 'datetime')).toBe('2026-10-19 08:30');
    expect(formatCellDateTime('08:30', 'time')).toBe('08:30:00');
    expect(formatCellDateTime('', 'date')).toBe('');
    expect(formatCellDateTime(undefined, 'datetime')).toBe('');
  });

  it('应该留空 DateTime.MinValue 当后端未填写时', () => {
    expect(formatCellDateTime('0001-01-01T00:00:00', 'date')).toBe('');
    expect(formatCellDateTime('0001-01-01 00:00:00', 'datetime')).toBe('');
    expect(formatCellDateTime('0001-01-01T00:00:00', 'time')).toBe('');
    // 正常日期不受影响
    expect(formatCellDateTime('2026-10-19T08:30:00', 'date')).toBe('2026-10-19');
  });

  it('应该把空值判为空串而 0/false 不算空 当决定显示占位符时', () => {
    expect(isBlankCell(null)).toBe(true);
    expect(isBlankCell('  ')).toBe(true);
    expect(isBlankCell(0)).toBe(false);
    expect(isBlankCell(false)).toBe(false);
  });
});

describe('engine/logic 必填判定', () => {
  it('应该返回第一个未填的必填字段 当非空字符串字段留空时', () => {
    // required:true → isRequiredField 判必填（口径唯一来源 fieldControl）
    const fields = [str('Code', '编号', { required: true }), str('Name', '名称', { required: false })];
    expect(findMissingRequiredField({ Code: '', Name: '' }, fields)?.name).toBe('Code');
    expect(findMissingRequiredField({ Code: 'A', Name: '' }, fields)).toBeNull();
  });

  it('应该容忍大小写键名 当详情返回 PascalCase 键时', () => {
    const fields = [str('Code', '编号', { required: true })];
    expect(findMissingRequiredField({ code: 'A' }, fields)).toBeNull();
  });

  it('应该把空数组视为未填 当多选字段提交时', () => {
    const fields = [str('Tags', '标签', { required: true, multiple: true })];
    expect(findMissingRequiredField({ Tags: [] }, fields)?.name).toBe('Tags');
    expect(findMissingRequiredField({ Tags: ['a'] }, fields)).toBeNull();
  });

  it('应该跳过 preset 判定为非必填的字段（requiredWhen=false 时留空可提交）', () => {
    const fields = [
      str('Logins', '登录次数', { nullable: false, requiredWhen: () => false }),
      str('Name', '名称', { required: true }),
    ];
    // 登录次数留空被 requiredWhen 放开，继续查后面的 Name
    expect(findMissingRequiredField({ Logins: '', Name: '' }, fields)?.name).toBe('Name');
    expect(findMissingRequiredField({ Logins: '', Name: 'A' }, fields)).toBeNull();
  });

  it('跳过不可见的必填字段并校验其余字段', () => {
    const fields = [str('Hidden', '隐藏字段', { required: true, visibleWhen: () => false }), str('Name', '名称', { required: true })];
    expect(findMissingRequiredField({}, fields)?.name).toBe('Name');
    expect(findMissingRequiredField({ name: 'A' }, fields)).toBeNull();
  });
});
