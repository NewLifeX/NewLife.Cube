/**
 * 字段 → 控件 映射单元测试（唯一真理源 fieldControl.ts）
 *
 * 覆盖架构设计 §3.2 映射总表全矩阵：
 *   resolveControl      → ControlType（表单编辑）
 *   resolveSearchControl → SearchControlType（动态搜索）
 *   resolveListControl  → ListControlType（列表渲染）
 *
 * 规则：ItemType 优先于 TypeName；Guid→readonly；枚举/单选/多选→LOV；
 *       数值→inputNumber；大文本(Length>=300)→textarea；未知→input 兜底。
 *
 * 运行：pnpm test:unit core/__tests__/fieldControl.spec.ts
 */
import { describe, it, expect } from 'vitest';
import type { FieldMeta } from '../types/field';
import {
  areaLevel,
  isMoneyItemType,
  isNumericMapKey,
  isPercentItemType,
  mapValueKey,
  normalizeEmptyTextValues,
  resolveMapSelectValue,
  serializeSubmitModel,
  parseDecimalItemType,
  resolveControl,
  resolveSearchControl,
  resolveListControl,
  isFullWidthControl,
  resolveNumberPrecision,
  resolveNumberStep,
  isRequiredField,
  hasDataSource,
} from '../utils/fieldControl';

/** 构造最小 FieldMeta 的便捷工厂 */
function f(partial: Partial<FieldMeta> & { name: string; typeName: string }): FieldMeta {
  return { itemType: undefined, length: 0, ...partial } as FieldMeta;
}

const ENUM_LOV = 'Enum.UserCenter.Areas.Test.测试枚举';

describe('resolveControl（表单编辑控件）', () => {
  it('短文本 String(Length<300) → input', () => {
    expect(resolveControl(f({ name: 'ShortText', typeName: 'String', length: 50 }))).toBe('input');
  });

  it('大文本 String(Length>=300) → textarea', () => {
    expect(resolveControl(f({ name: 'LongText', typeName: 'String', length: 500 }))).toBe('textarea');
  });

  it('数值 Int32/Int64/Decimal/Double/Single → inputNumber', () => {
    for (const t of ['Int32', 'Int64', 'Decimal', 'Double', 'Single']) {
      expect(resolveControl(f({ name: 'N', typeName: t })), t).toBe('inputNumber');
    }
  });

  it('布尔 Boolean → switch', () => {
    expect(resolveControl(f({ name: 'Enable', typeName: 'Boolean' }))).toBe('switch');
  });

  it('日期 DateTime → datePicker', () => {
    expect(resolveControl(f({ name: 'CreateTime', typeName: 'DateTime' }))).toBe('datePicker');
  });

  it('时间 TimeSpan → timePicker', () => {
    expect(resolveControl(f({ name: 'Span', typeName: 'TimeSpan' }))).toBe('timePicker');
  });

  it('枚举(带 lovCode) → lov', () => {
    expect(resolveControl(f({ name: 'Kind', typeName: '测试枚举', lovCode: ENUM_LOV }))).toBe('lov');
  });

  it('singleSelect(itemType) + lovCode → lov', () => {
    expect(
      resolveControl(f({ name: 'SingleVal', typeName: 'Int32', itemType: 'singleSelect', lovCode: ENUM_LOV })),
    ).toBe('lov');
  });

  it('multipleSelect(itemType) + lovCode → lovMulti', () => {
    expect(
      resolveControl(
        f({ name: 'MultiVal', typeName: 'String', itemType: 'multipleSelect', lovCode: ENUM_LOV }),
      ),
    ).toBe('lovMulti');
  });

  it('lovCode + multiple=true → lovMulti', () => {
    expect(resolveControl(f({ name: 'X', typeName: 'String', lovCode: ENUM_LOV, multiple: true }))).toBe(
      'lovMulti',
    );
  });

  it('ItemType=file → upload', () => {
    expect(resolveControl(f({ name: 'FileUrl', typeName: 'String', itemType: 'file' }))).toBe('upload');
  });

  it('ItemType=image → image', () => {
    expect(resolveControl(f({ name: 'Avatar', typeName: 'String', itemType: 'image' }))).toBe('image');
  });

  it('ItemType=json → json', () => {
    expect(resolveControl(f({ name: 'JsonVal', typeName: 'String', itemType: 'json' }))).toBe('json');
  });

  it('ItemType=user → 远程用户选择', () => {
    expect(resolveControl(f({ name: 'UserId', typeName: 'Int32', itemType: 'user' }))).toBe('user');
  });

  it('ItemType=html → richHtml', () => {
    expect(resolveControl(f({ name: 'HtmlVal', typeName: 'String', itemType: 'html' }))).toBe('richHtml');
  });

  it('ItemType=markdown → richMarkdown', () => {
    expect(resolveControl(f({ name: 'Md', typeName: 'String', itemType: 'markdown' }))).toBe('richMarkdown');
  });

  it('ItemType=color → color', () => {
    expect(resolveControl(f({ name: 'ColorVal', typeName: 'String', itemType: 'color' }))).toBe('color');
  });

  it('ItemType=icon → icon', () => {
    expect(resolveControl(f({ name: 'IconVal', typeName: 'String', itemType: 'icon' }))).toBe('icon');
  });

  it('ItemType=mail → email', () => {
    expect(resolveControl(f({ name: 'MailVal', typeName: 'String', itemType: 'mail' }))).toBe('email');
  });

  it('ItemType=mobile → tel', () => {
    expect(resolveControl(f({ name: 'MobileVal', typeName: 'String', itemType: 'mobile' }))).toBe('tel');
  });

  it('ItemType=url → url', () => {
    expect(resolveControl(f({ name: 'UrlVal', typeName: 'String', itemType: 'url' }))).toBe('url');
  });

  it('ItemType=password → password（对齐 MVC 遮蔽输入）', () => {
    expect(resolveControl(f({ name: 'Pass', typeName: 'String', itemType: 'password' }))).toBe('password');
  });

  it('ItemType=phone/fax → tel，email → email（MVC 别名对齐）', () => {
    expect(resolveControl(f({ name: 'Phone', typeName: 'String', itemType: 'phone' }))).toBe('tel');
    expect(resolveControl(f({ name: 'Fax', typeName: 'String', itemType: 'fax' }))).toBe('tel');
    expect(resolveControl(f({ name: 'Email', typeName: 'String', itemType: 'email' }))).toBe('email');
  });

  it('ItemType=textarea → textarea，richtext → richHtml', () => {
    expect(resolveControl(f({ name: 'Brief', typeName: 'String', itemType: 'textarea' }))).toBe('textarea');
    expect(resolveControl(f({ name: 'Rich', typeName: 'String', itemType: 'richtext' }))).toBe('richHtml');
  });

  it('ItemType=avatar/attachment → image/upload', () => {
    expect(resolveControl(f({ name: 'Photo', typeName: 'String', itemType: 'avatar' }))).toBe('image');
    expect(resolveControl(f({ name: 'Doc', typeName: 'String', itemType: 'attachment' }))).toBe('upload');
  });

  it('ItemType=number → inputNumber', () => {
    expect(resolveControl(f({ name: 'Num', typeName: 'String', itemType: 'number' }))).toBe('inputNumber');
  });

  it('ItemType 大小写与空格归一（PASSWORD / Phone /  Textarea ）', () => {
    expect(resolveControl(f({ name: 'Pass', typeName: 'String', itemType: 'PASSWORD' }))).toBe('password');
    expect(resolveControl(f({ name: 'Phone', typeName: 'String', itemType: 'Phone' }))).toBe('tel');
    expect(resolveControl(f({ name: 'Brief', typeName: 'String', itemType: '  Textarea ' }))).toBe('textarea');
  });

  it('未知 ItemType 回退 TypeName 推断，不抛异常', () => {
    expect(resolveControl(f({ name: 'N', typeName: 'Int32', itemType: 'not-a-type' }))).toBe('inputNumber');
    expect(resolveControl(f({ name: 'S', typeName: 'String', length: 40, itemType: 'not-a-type' }))).toBe('input');
  });

  it('Guid → readonly', () => {
    expect(resolveControl(f({ name: 'GuidVal', typeName: 'Guid' }))).toBe('readonly');
  });

  it('未知类型兜底 → input（永不白屏）', () => {
    expect(resolveControl(f({ name: 'Weird', typeName: 'SomeUnknownType' }))).toBe('input');
  });

  it('枚举类型名(无 lovCode) 兜底 → lov', () => {
    expect(resolveControl(f({ name: 'E', typeName: 'Enum' }))).toBe('lov');
  });
});

describe('resolveSearchControl（动态搜索控件）', () => {
  it('String → text', () => {
    expect(resolveSearchControl(f({ name: 'S', typeName: 'String' }))).toBe('text');
  });

  it('数值无数据源时不提供搜索 → hidden', () => {
    // 没有枚举/关联数据源的数值列只能做 min/max 区间，对运营无意义，按约定不显示
    expect(resolveSearchControl(f({ name: 'N', typeName: 'Int32' }))).toBe('hidden');
    expect(resolveSearchControl(f({ name: 'N', typeName: 'Int32', dataSource: { '1': '一' } }))).toBe('lov');
    expect(resolveSearchControl(f({ name: 'N', typeName: 'Int32', mapField: 'N', mapProvider: { entity: 'Tenant' } }))).toBe('map');
  });

  it('Boolean → switch', () => {
    expect(resolveSearchControl(f({ name: 'B', typeName: 'Boolean' }))).toBe('switch');
  });

  it('DateTime → datetimeRange（ListSearchBar 已消费）', () => {
    expect(resolveSearchControl(f({ name: 'D', typeName: 'DateTime' }))).toBe('datetimeRange');
  });

  it('ItemType=date 的 DateTime → dateRange（只到年月日）', () => {
    expect(resolveSearchControl(f({ name: 'Birthday', typeName: 'DateTime', itemType: 'date' }))).toBe(
      'dateRange',
    );
    // 大小写与空白同样归一
    expect(resolveSearchControl(f({ name: 'Day', typeName: 'DateTime', itemType: ' DATE ' }))).toBe(
      'dateRange',
    );
  });

  it('TimeSpan → timeRange', () => {
    expect(resolveSearchControl(f({ name: 'T', typeName: 'TimeSpan' }))).toBe('timeRange');
  });

  it('file/image → fileExists', () => {
    expect(resolveSearchControl(f({ name: 'F', typeName: 'String', itemType: 'file' }))).toBe('fileExists');
    expect(resolveSearchControl(f({ name: 'I', typeName: 'String', itemType: 'image' }))).toBe('fileExists');
  });

  it('singleSelect → lov', () => {
    expect(resolveSearchControl(f({ name: 'S', typeName: 'Int32', itemType: 'singleSelect', lovCode: ENUM_LOV }))).toBe(
      'lov',
    );
  });

  it('multipleSelect → lovMulti', () => {
    expect(
      resolveSearchControl(f({ name: 'M', typeName: 'String', itemType: 'multipleSelect', lovCode: ENUM_LOV })),
    ).toBe('lovMulti');
  });

  it('lovCode + multiple → lovMulti', () => {
    expect(resolveSearchControl(f({ name: 'M', typeName: 'String', lovCode: ENUM_LOV, multiple: true }))).toBe(
      'lovMulti',
    );
  });

  it('mail/mobile/url → text', () => {
    expect(resolveSearchControl(f({ name: 'M', typeName: 'String', itemType: 'mail' }))).toBe('text');
    expect(resolveSearchControl(f({ name: 'P', typeName: 'String', itemType: 'mobile' }))).toBe('text');
    expect(resolveSearchControl(f({ name: 'U', typeName: 'String', itemType: 'url' }))).toBe('text');
  });
});

describe('resolveListControl（列表渲染控件）', () => {
  it('String → text', () => {
    expect(resolveListControl(f({ name: 'S', typeName: 'String' }))).toBe('text');
  });

  it('数值 → number', () => {
    expect(resolveListControl(f({ name: 'N', typeName: 'Decimal' }))).toBe('number');
  });

  it('Boolean → boolean', () => {
    expect(resolveListControl(f({ name: 'B', typeName: 'Boolean' }))).toBe('boolean');
  });

  it('DateTime → date', () => {
    expect(resolveListControl(f({ name: 'D', typeName: 'DateTime' }))).toBe('date');
  });

  it('TimeSpan → time', () => {
    expect(resolveListControl(f({ name: 'T', typeName: 'TimeSpan' }))).toBe('time');
  });

  it('image → image', () => {
    expect(resolveListControl(f({ name: 'I', typeName: 'String', itemType: 'image' }))).toBe('image');
  });

  it('file → file', () => {
    expect(resolveListControl(f({ name: 'F', typeName: 'String', itemType: 'file' }))).toBe('file');
  });

  it('image-*/file-* 前缀同样识别为图片/附件', () => {
    expect(resolveListControl(f({ name: 'I', typeName: 'String', itemType: 'image-jpg' }))).toBe('image');
    expect(resolveListControl(f({ name: 'F', typeName: 'String', itemType: 'file-zip' }))).toBe('file');
  });

  it('password/textarea 等文本类别名在列表按文本呈现', () => {
    expect(resolveListControl(f({ name: 'P', typeName: 'String', itemType: 'password' }))).toBe('text');
    expect(resolveListControl(f({ name: 'T', typeName: 'String', itemType: 'textarea' }))).toBe('text');
  });

  it('color → color', () => {
    expect(resolveListControl(f({ name: 'C', typeName: 'String', itemType: 'color' }))).toBe('color');
  });

  it('icon → icon', () => {
    expect(resolveListControl(f({ name: 'I', typeName: 'String', itemType: 'icon' }))).toBe('icon');
  });

  it('json → json', () => {
    expect(resolveListControl(f({ name: 'J', typeName: 'String', itemType: 'json' }))).toBe('json');
  });

  it('html/markdown → html', () => {
    expect(resolveListControl(f({ name: 'H', typeName: 'String', itemType: 'html' }))).toBe('html');
    expect(resolveListControl(f({ name: 'M', typeName: 'String', itemType: 'markdown' }))).toBe('html');
  });

  it('mail/mobile/url → text', () => {
    expect(resolveListControl(f({ name: 'M', typeName: 'String', itemType: 'mail' }))).toBe('text');
    expect(resolveListControl(f({ name: 'P', typeName: 'String', itemType: 'mobile' }))).toBe('text');
    expect(resolveListControl(f({ name: 'U', typeName: 'String', itemType: 'url' }))).toBe('text');
  });

  it('singleSelect/multipleSelect → lov', () => {
    expect(resolveListControl(f({ name: 'S', typeName: 'Int32', itemType: 'singleSelect', lovCode: ENUM_LOV }))).toBe(
      'lov',
    );
    expect(
      resolveListControl(f({ name: 'M', typeName: 'String', itemType: 'multipleSelect', lovCode: ENUM_LOV })),
    ).toBe('lov');
  });

  it('Guid → readonly', () => {
    expect(resolveListControl(f({ name: 'G', typeName: 'Guid' }))).toBe('readonly');
  });

  it('lovCode/Enum → lov', () => {
    expect(resolveListControl(f({ name: 'K', typeName: '测试枚举', lovCode: ENUM_LOV }))).toBe('lov');
    expect(resolveListControl(f({ name: 'E', typeName: 'Enum' }))).toBe('lov');
  });
});

describe('isFullWidthControl（全宽控件）', () => {
  it('textarea/json/richHtml/richMarkdown/upload/image/lovMulti 全宽', () => {
    for (const c of ['textarea', 'json', 'richHtml', 'richMarkdown', 'upload', 'image', 'lovMulti'] as const) {
      expect(isFullWidthControl(c), c).toBe(true);
    }
  });

  it('input/switch/datePicker 非全宽', () => {
    for (const c of ['input', 'switch', 'datePicker', 'lov', 'color', 'icon'] as const) {
      expect(isFullWidthControl(c), c).toBe(false);
    }
  });
});

describe('resolveNumberPrecision / resolveNumberStep（数值精度）', () => {
  it('后端返回有效精度（scale>0）→ 直接用返回的精度', () => {
    // Decimal Scale=2 → 2 位
    expect(resolveNumberPrecision(f({ name: 'DecimalVal', typeName: 'Decimal', scale: 2 }))).toBe(2);
    // Double 显式配置 3 位 → 3 位（即使类型默认是 8）
    expect(resolveNumberPrecision(f({ name: 'DoubleVal', typeName: 'Double', scale: 3 }))).toBe(3);
    // 步进随返回精度
    expect(resolveNumberStep(f({ name: 'DecimalVal', typeName: 'Decimal', scale: 2 }))).toBe(0.01);
  });

  it('后端返回 0 精度（未配置）→ 按类型给默认精度', () => {
    // scale=0 视为未配置：单精度 → 4 位，双精度 → 8 位
    expect(resolveNumberPrecision(f({ name: 'FloatVal', typeName: 'Single', scale: 0 }))).toBe(4);
    expect(resolveNumberPrecision(f({ name: 'DoubleVal', typeName: 'Double', scale: 0 }))).toBe(8);
    // 后端干脆没下发 scale，同样走默认
    expect(resolveNumberPrecision(f({ name: 'DoubleVal', typeName: 'Double' }))).toBe(8);
    // 十进制未配置 → 2 位默认
    expect(resolveNumberPrecision(f({ name: 'DecimalVal', typeName: 'Decimal', scale: 0 }))).toBe(2);
  });

  it('整数类型（Int32/Int64）→ 0 位小数，与 scale 无关', () => {
    expect(resolveNumberPrecision(f({ name: 'Int32Val', typeName: 'Int32' }))).toBe(0);
    expect(resolveNumberPrecision(f({ name: 'Int64Val', typeName: 'Int64', scale: 0 }))).toBe(0);
    expect(resolveNumberStep(f({ name: 'Int32Val', typeName: 'Int32' }))).toBe(1);
  });

  it('未识别数值类型 → undefined（不限制进度）', () => {
    expect(resolveNumberPrecision(f({ name: 'X', typeName: 'UnknownNum' }))).toBeUndefined();
  });
});

describe('ItemType 扩展：percent / money / decimal(p,s) / 前缀', () => {
  it('percent / money / decimal(p,s) → inputNumber', () => {
    expect(resolveControl(f({ name: 'Rate', typeName: 'Double', itemType: 'percent' }))).toBe('inputNumber');
    expect(resolveControl(f({ name: 'Amount', typeName: 'Decimal', itemType: 'Money' }))).toBe('inputNumber');
    expect(resolveControl(f({ name: 'Price', typeName: 'Decimal', itemType: 'decimal(18,3)' }))).toBe('inputNumber');
  });

  it('file-zip / image-small 前缀 → upload / image', () => {
    expect(resolveControl(f({ name: 'Zip', typeName: 'String', itemType: 'file-zip' }))).toBe('upload');
    expect(resolveControl(f({ name: 'Pic', typeName: 'String', itemType: 'image-small' }))).toBe('image');
  });

  it('搜索与列表对 percent / money 走数值口径', () => {
    expect(resolveSearchControl(f({ name: 'Rate', typeName: 'Double', itemType: 'percent' }))).toBe('numberRange');
    expect(resolveSearchControl(f({ name: 'Amount', typeName: 'Decimal', itemType: 'Money' }))).toBe('numberRange');
    expect(resolveListControl(f({ name: 'Amount', typeName: 'Decimal', itemType: 'Money' }))).toBe('number');
    expect(resolveListControl(f({ name: 'Price', typeName: 'Decimal', itemType: 'decimal(18,3)' }))).toBe('number');
  });

  it('decimal(p,s) 的 scale 优先于 BindColumn.Scale', () => {
    const field = f({ name: 'Price', typeName: 'Decimal', itemType: 'decimal(18,3)', scale: 2 });
    expect(parseDecimalItemType(field.itemType)).toEqual({ precision: 18, scale: 3 });
    expect(resolveNumberPrecision(field)).toBe(3);
    expect(resolveNumberStep(field)).toBe(0.001);
  });

  it('ItemType 判定不区分大小写', () => {
    expect(isPercentItemType('Percentage')).toBe(true);
    expect(isPercentItemType('percent')).toBe(true);
    expect(isMoneyItemType('MONEY')).toBe(true);
    expect(isMoneyItemType('decimal(18,2)')).toBe(false);
  });

  it('area1~4 映射为地区级联并解析层级', () => {
    for (const level of [1, 2, 3, 4]) {
      const field = f({ name: 'AreaId', typeName: 'Int32', itemType: `area${level}` });
      expect(resolveControl(field)).toBe('area');
      expect(resolveSearchControl(field)).toBe('area');
      expect(areaLevel(field)).toBe(level);
    }
    expect(areaLevel(f({ name: 'AreaId', typeName: 'Int32', itemType: 'area' }))).toBe(3);
  });
});

describe('映射字段与字典多选', () => {
  const roleOptions = { '0': '（无）', '1': '管理员', '3': '普通用户' };

  it('映射字段带数据源 → mapSelect，读写键是关联键', () => {
    const field = f({
      name: 'RoleName',
      typeName: 'String',
      mapField: 'RoleID',
      mapTypeName: 'Int32',
      dataSource: roleOptions,
    });

    expect(resolveControl(field)).toBe('mapSelect');
    expect(mapValueKey(field)).toBe('RoleID');
    expect(isNumericMapKey(field)).toBe(true);
    expect(hasDataSource(field)).toBe(true);
  });

  it('映射字段没有数据源 → mapInput（退回键值输入）', () => {
    const field = f({ name: 'RoleName', typeName: 'String', mapField: 'RoleID', mapTypeName: 'Int32' });

    expect(resolveControl(field)).toBe('mapInput');
    expect(hasDataSource(field)).toBe(false);
    expect(isNumericMapKey(field)).toBe(true);
  });

  it('字符串/复合映射键没有数据源 → readonly（展示虚拟值，如角色组名称）', () => {
    const field = f({ name: 'RoleNames', typeName: 'String', mapField: 'RoleIds', readOnly: true });

    expect(resolveControl(field)).toBe('readonly');
    expect(isNumericMapKey(field)).toBe(false);
  });

  it('字典字段未声明多选 → select，声明多选 → multiSelect', () => {
    expect(
      resolveControl(f({ name: 'Kind', typeName: 'String', dataSource: { '1': '甲' } })),
    ).toBe('select');
    expect(
      resolveControl(
        f({ name: 'RoleIds', typeName: 'String', dataSource: roleOptions, multiple: true }),
      ),
    ).toBe('multiSelect');
    expect(
      resolveControl(
        f({ name: 'RoleIds', typeName: 'String', itemType: 'multipleSelect', dataSource: roleOptions }),
      ),
    ).toBe('multiSelect');
  });

  it('映射字段配值集码 → 远程 LOV 优先（大数据量关联表）', () => {
    const field = f({
      name: 'RoleName',
      typeName: 'String',
      mapField: 'RoleID',
      lovCode: 'Role',
      dataSource: roleOptions,
    });

    expect(resolveControl(field)).toBe('lov');
  });

  it('映射字段不做必填，避免虚拟属性不可空导致无法提交', () => {
    const field = f({ name: 'RoleName', typeName: 'String', mapField: 'RoleID', dataSource: roleOptions });
    expect(isRequiredField(field)).toBe(false);
  });

  it('映射下拉有关联键时按选项类型回显', () => {
    const field = f({ name: 'RoleName', typeName: 'String', mapField: 'RoleID', dataSource: roleOptions });
    expect(resolveMapSelectValue(field, (key) => (key === 'RoleID' ? 3 : undefined))).toBe(3);
    expect(resolveMapSelectValue(field, (key) => (key === 'RoleID' ? '3' : undefined))).toBe(3);
  });

  it('映射下拉缺关联键时用展示名反查', () => {
    const field = f({ name: 'RoleName', typeName: 'String', mapField: 'RoleID', dataSource: roleOptions });
    expect(resolveMapSelectValue(field, (key) => (key === 'RoleName' ? '普通用户' : undefined))).toBe(3);
  });
});

describe('时长字段（ItemType=TimeSpan）', () => {
  it('TimeSpan 字段渲染时长分栏输入，而不是裸数字或时钟选择', () => {
    const field = f({
      name: 'OnlineTime',
      typeName: 'Int32',
      itemType: 'TimeSpan',
      description: '累计在线总时间，单位秒',
    });

    expect(resolveControl(field)).toBe('timeSpan');
  });

  it('ItemType 大小写与空格归一，前缀形式同样识别', () => {
    expect(resolveControl(f({ name: 'A', typeName: 'Int32', itemType: ' timespan ' }))).toBe('timeSpan');
    expect(resolveControl(f({ name: 'B', typeName: 'Int32', itemType: 'TimeSpan:hh\\:mm' }))).toBe('timeSpan');
  });

  it('未声明 ItemType 时仍是原口径（CLR TimeSpan → timePicker，数值 → inputNumber）', () => {
    expect(resolveControl(f({ name: 'C', typeName: 'TimeSpan' }))).toBe('timePicker');
    expect(resolveControl(f({ name: 'D', typeName: 'Int32' }))).toBe('inputNumber');
  });
});

describe('normalizeEmptyTextValues 提交前空串归一', () => {
  it('文本字段的 null/undefined 转空串，其余类型原样保留', () => {
    const fields = [
      f({ name: 'Name', typeName: 'String' }),
      f({ name: 'Count', typeName: 'Int32' }),
      f({ name: 'Enable', typeName: 'Boolean' }),
    ];
    const model = { name: null, count: 0, enable: false };

    expect(normalizeEmptyTextValues(model, fields)).toEqual({ name: '', count: 0, enable: false });
  });

  it('字段名 PascalCase 与模型键 camelCase 不区分大小写匹配', () => {
    const out = normalizeEmptyTextValues({ displayName: null }, [f({ name: 'DisplayName', typeName: 'String' })]);

    expect(out).toEqual({ displayName: '' });
  });

  it('非空文本、非文本字段的空值都不改写，且不修改入参', () => {
    const model = { name: 'cube', remark: null };
    const out = normalizeEmptyTextValues(model, [f({ name: 'Name', typeName: 'String' })]);

    expect(out).toEqual({ name: 'cube', remark: null });
    expect(out).not.toBe(model);
    expect(model.name).toBe('cube');
  });
});

describe('serializeSubmitModel 多选字段名大小写', () => {
  it('字段名 PascalCase 与模型键 camelCase 不区分大小写，数组收成逗号串', () => {
    const fields = [f({ name: 'RoleIds', typeName: 'String', multiple: true })];
    const out = serializeSubmitModel({ roleIds: [1, 3], name: 'a' }, fields);

    expect(out.roleIds).toBe('1,3');
    expect(out.name).toBe('a');
  });

  it('多选值不是数组时原样透传', () => {
    const fields = [f({ name: 'RoleIds', typeName: 'String', multiple: true })];
    expect(serializeSubmitModel({ roleIds: ',1,3,' }, fields).roleIds).toBe(',1,3,');
  });
});

describe('serializeSubmitModel 默认值兜底', () => {
  it('留空（空串/undefined）按 field.defaultValue 回填，有值不覆盖', () => {
    const fields = [
      f({ name: 'Logins', typeName: 'Int32', defaultValue: 0 }),
      f({ name: 'OnlineTime', typeName: 'Int32', defaultValue: 0 }),
      f({ name: 'Age', typeName: 'Int32', defaultValue: 0 }),
    ];

    const out = serializeSubmitModel({ Logins: '', OnlineTime: undefined, Age: 18 }, fields);
    expect(out.Logins).toBe(0);
    expect(out.OnlineTime).toBe(0);
    expect(out.Age).toBe(18);
  });

  it('模型里没有该键时不凭空补键（编辑详情未下发该列时不动它）', () => {
    const fields = [f({ name: 'Logins', typeName: 'Int32', defaultValue: 0 })];
    const out = serializeSubmitModel({ Name: 'a' }, fields);
    expect('Logins' in out).toBe(false);
  });
});

describe('isRequiredField（必填判定）', () => {
  it('采用元数据布尔值，包括覆盖可空性和本地条件', () => {
    expect(isRequiredField(f({ name: 'Name', typeName: 'String', nullable: true, required: true }))).toBe(true);
    expect(isRequiredField(f({ name: 'Age', typeName: 'Int32', nullable: false, required: false }))).toBe(false);
    expect(isRequiredField(f({ name: 'Enable', typeName: 'Boolean', required: true }))).toBe(true);
  });

  it('兼容旧字段并保留预设，同时跳过只读控件', () => {
    // 旧版缺少 required 时保留默认推导，传入 model 时按 preset 条件求值。
    expect(isRequiredField(f({ name: 'Name', typeName: 'String', nullable: false }))).toBe(true);
    expect(isRequiredField(f({ name: 'Name', typeName: 'String', required: true, requiredWhen: () => false }), {})).toBe(false);
    expect(isRequiredField(f({ name: 'Token', typeName: 'Guid', itemType: 'text', required: true }))).toBe(false);
  });

  it('选填的不可空数值清空时省略，保留零和可空数值的 null', () => {
    // 数值字段留空时区分省略、有效的零以及数据库允许的 null。
    const fields = [
      f({ name: 'Age', typeName: 'Int32', required: false }),
      f({ name: 'Ex1', typeName: 'Int32', required: false }),
      f({ name: 'Ex2', typeName: 'Int32', required: false }),
      f({ name: 'Rating', typeName: 'Double', nullable: true, required: false }),
    ];
    expect(serializeSubmitModel({ age: null, ex1: '', ex2: 0, rating: null }, fields))
      .toEqual({ ex2: 0, rating: null });
  });

  it('将必填映射控件唯一回显的选项写入关联键', () => {
    // 显示名可能重复，只有唯一匹配才能补齐关联键。
    const field = f({ name: 'RoleName', typeName: 'String', mapField: 'RoleId', required: true, dataSource: { 7: 'Editor' } });
    expect(serializeSubmitModel({ roleName: 'Editor' }, [field])).toHaveProperty('RoleId', 7);
    expect(serializeSubmitModel({ roleName: 'Editor' }, [{ ...field, dataSource: { 7: 'Editor', 8: 'Editor' } }]))
      .not.toHaveProperty('RoleId');
  });

  it('未声明布尔值的本地字段仍可声明模型条件', () => {
    // 不传 model 时使用静态规则，传入 model 后根据当前表单值计算动态必填。
    const field = f({ name: 'Reason', typeName: 'String', nullable: true, requiredWhen: (model) => model.enabled === true });
    expect(isRequiredField(field)).toBe(false);
    expect(isRequiredField(field, { enabled: true })).toBe(true);
    expect(isRequiredField(field, { enabled: false })).toBe(false);
  });
});
