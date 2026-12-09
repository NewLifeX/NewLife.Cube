/**
 * 离线中国地图的名称归一与地图 option 组装
 *
 * 地区库的省名是「广东省」「内蒙古自治区」这类全称，地图 GeoJSON 多用「广东」「内蒙古」简称，
 * 两边对不上时省份不会有颜色。各皮肤此前各写了一份同样的别名表与归一逻辑，
 * 统一收敛到本模块；皮肤只负责「GeoJSON 从哪个路径加载」「用哪个 echarts 实例注册地图」。
 *
 * 本模块不 import 任何图表库：option 按结构读写，主仓 echarts 5 与其余皮肤 echarts 6 共用同一份。
 */

/** 地图注册名。与 ECharts map 系列、散点 coordinateSystem 共用 */
export const CHINA_MAP_NAME = 'china';

/** 简称 → 全称 */
export const PROVINCE_FULL_NAMES: Record<string, string> = {
  北京: '北京市',
  天津: '天津市',
  上海: '上海市',
  重庆: '重庆市',
  河北: '河北省',
  山西: '山西省',
  辽宁: '辽宁省',
  吉林: '吉林省',
  黑龙江: '黑龙江省',
  江苏: '江苏省',
  浙江: '浙江省',
  安徽: '安徽省',
  福建: '福建省',
  江西: '江西省',
  山东: '山东省',
  河南: '河南省',
  湖北: '湖北省',
  湖南: '湖南省',
  广东: '广东省',
  海南: '海南省',
  四川: '四川省',
  贵州: '贵州省',
  云南: '云南省',
  陕西: '陕西省',
  甘肃: '甘肃省',
  青海: '青海省',
  台湾: '台湾省',
  内蒙古: '内蒙古自治区',
  广西: '广西壮族自治区',
  西藏: '西藏自治区',
  宁夏: '宁夏回族自治区',
  新疆: '新疆维吾尔自治区',
  香港: '香港特别行政区',
  澳门: '澳门特别行政区',
};

/** 行政区划后缀。长的在前，避免「自治区」抢先匹配 */
const PROVINCE_SUFFIX = /(特别行政区|维吾尔自治区|壮族自治区|回族自治区|自治区|省|市)$/u;

/**
 * 把地区名称统一成简称，供地图数据与 GeoJSON 对照。
 *
 * @param name 地区名（全称、简称均可）
 * @returns 简称；无法识别时去掉后缀原样返回
 * @example toProvinceShortName('广东省') // '广东'
 * @example toProvinceShortName('内蒙古自治区') // '内蒙古'
 */
export function toProvinceShortName(name: string | null | undefined): string {
  const text = (name ?? '').trim();
  if (!text) return text;

  const short = text.replace(PROVINCE_SUFFIX, '');
  if (PROVINCE_FULL_NAMES[short]) return short;
  if (PROVINCE_FULL_NAMES[text]) return text;
  return short || text;
}

/**
 * 把地区名称归一成地图能识别的省名。
 *
 * @param name 地区名（可能带「省」「市」「自治区」等后缀，也可能是简称）
 * @returns 匹配 GeoJSON 用的省名；无法识别时原样返回
 * @example normalizeProvinceName('广东') // '广东省'
 */
export function normalizeProvinceName(name: string | null | undefined): string {
  const text = (name ?? '').trim();
  if (!text) return text;
  if (text in PROVINCE_FULL_NAMES) return PROVINCE_FULL_NAMES[text];

  const short = text.replace(PROVINCE_SUFFIX, '');
  return PROVINCE_FULL_NAMES[short] ?? text;
}

/** ECharts option 的宽松形态：结构按约定读取，类型由各皮肤自行声明 */
export type ChartOptionLike = Record<string, unknown>;

/**
 * 判断是否为地图系列。
 *
 * @param series 单个系列对象
 * @returns 系列 `type` 为 `map` 时返回 true
 */
export function isMapSeries(series: unknown): boolean {
  return !!series && typeof series === 'object' && (series as Record<string, unknown>).type === 'map';
}

/**
 * 判断是否为经纬度散点系列（`type=scatter` 且 `coordinateSystem=geo`）。
 *
 * 这类系列需要一个 `geo` 组件作坐标系，否则渲染时会无处落脚。
 *
 * @param series 单个系列对象
 * @returns 是否经纬度散点系列
 */
export function isGeoScatterSeries(series: unknown): boolean {
  if (!series || typeof series !== 'object') return false;
  const one = series as Record<string, unknown>;
  return one.type === 'scatter' && one.coordinateSystem === 'geo';
}

/**
 * 地图 option 归一。
 *
 * 后端的 map 系列只给 `map: 'china'` 与数据，按经纬度的散点用 `coordinateSystem: 'geo'`；
 * 只注册地图而不补 `geo` 组件时散点无处落脚。这里做三件事：
 * 1. 地图系列的数据名转简称，与 GeoJSON 对上；
 * 2. 把地图系列的图形参数复制到 `geo` 组件，让散点有坐标系；
 * 3. 地图系列改用 `geoIndex: 0` 复用该 `geo`，避免同一份数据被画两遍。
 *
 * @param option 原始 option
 * @returns 归一后的 option；非地图 option 原样返回（引用不变）
 * @example normalizeMapOption({ series: [{ type: 'map', data: [{ name: '广东省', value: 3 }] }] })
 */
export function normalizeMapOption<T extends ChartOptionLike>(option: T): T {
  const series = option.series;
  if (!Array.isArray(series)) return option;
  if (!series.some(isMapSeries)) return option;

  const mapSeries = series.find(isMapSeries) as Record<string, unknown>;
  const nextSeries = series.map((one) => {
    const s = (one ?? {}) as Record<string, unknown>;
    if (!isMapSeries(s) || !Array.isArray(s.data)) return one;
    return {
      ...s,
      map: CHINA_MAP_NAME,
      data: (s.data as Array<Record<string, unknown>>).map((d) => ({
        ...d,
        name: toProvinceShortName(String(d.name ?? '')),
      })),
    };
  });

  const geo = {
    map: CHINA_MAP_NAME,
    roam: true,
    zoom: Number(mapSeries.zoom ?? 1.2),
    label: mapSeries.label,
    itemStyle: mapSeries.itemStyle,
    emphasis: mapSeries.emphasis,
  };
  const withGeo = nextSeries.map((s) => (isMapSeries(s) ? { ...(s as Record<string, unknown>), geoIndex: 0 } : s));

  return { ...option, geo, series: withGeo };
}

/**
 * 地图数据是否全为零。
 *
 * 只有零值时 visualMap 着色没有意义，可显示空状态。`value` 可能是标量，
 * 也可能是 `[经度, 纬度, 数值]` 这类数组，两种情况都要看真实数值。
 *
 * @param option option
 * @returns 无地图系列、无数据或数据值全为 0 时返回 true
 */
export function isMapChartEmpty(option: ChartOptionLike): boolean {
  const series = option.series;
  if (!Array.isArray(series)) return true;

  const mapSeries = series.find(isMapSeries) as { data?: Array<Record<string, unknown>> } | undefined;
  const data = mapSeries?.data;
  if (!Array.isArray(data) || data.length === 0) return true;

  return data.every((one) => {
    const value = one?.value;
    // 地图系列的数据是 { name, value } 标量；遇到数组时按各皮肤既有口径取首元素
    if (Array.isArray(value)) return Number(value[0] ?? 0) === 0;
    return Number(value ?? 0) === 0;
  });
}
