/**
 * 省份简称 → 行政区划名称。
 *
 * 地区库的省名是「广东省」「内蒙古自治区」这类全称，地图 GeoJSON 多用简称，
 * 两者对不上时地图不会有颜色，因此这里做一次归一化。
 */
const PROVINCE_ALIAS: Record<string, string> = {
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

/**
 * 把地区名称统一成简称，供地图数据与 GeoJSON 对照。
 *
 * 地图 GeoJSON 用「北京」「内蒙古」这类简称，地区库是「北京市」「内蒙古自治区」全称；
 * 数据侧与地图侧都过一遍本函数，名称就能对上。
 *
 * @param name 地区名（全称、简称均可）
 * @returns 简称；无法识别时原样返回
 */
export function toProvinceShortName(name: string): string {
  const text = (name ?? '').trim();
  if (!text) return text;

  // 去掉行政区划后缀
  const short = text.replace(/(特别行政区|维吾尔自治区|壮族自治区|回族自治区|自治区|省|市)$/u, '');
  // 简称本身就在别名表里时直接返回，兼容「内蒙古自治区」→「内蒙古」
  if (PROVINCE_ALIAS[short]) return short;
  if (PROVINCE_ALIAS[text]) return text;
  return short || text;
}

/**
 * 把地区名称归一成地图能识别的省名。
 *
 * @param name 地区名（可能带「省」「市」「自治区」等后缀，也可能是简称）
 * @returns 匹配 GeoJSON 用的省名；无法识别时原样返回
 */
export function normalizeProvinceName(name: string): string {
  const text = (name ?? '').trim();
  if (!text) return text;

  // 已经是全称的直接用
  for (const full of Object.values(PROVINCE_ALIAS)) {
    if (text === full) return full;
  }

  // 去掉后缀后按简称查表，兼顾「内蒙古自治区」「广西壮族自治区」这类写法
  const short = text.replace(/(特别行政区|维吾尔自治区|壮族自治区|回族自治区|自治区|省|市)$/u, '');
  return PROVINCE_ALIAS[short] ?? PROVINCE_ALIAS[text] ?? text;
}

/** 地图注册名。与 ECharts map 类型、散点 coordinateSystem 共用 */
export const CHINA_MAP_NAME = 'china';

/** 已加载过的省级边界，避免同一会话重复请求 */
const provinceCache = new Map<string, unknown>();

/** 省名 → 省级边界文件。按需加载，离线数据随包发布，不依赖任何在线地图服务 */
const PROVINCE_FILE: Record<string, () => Promise<{ default?: unknown }>> = {
  北京市: () => import('china-geojson/src/geojson/bei_jing_geo.json'),
  天津市: () => import('china-geojson/src/geojson/tian_jin_geo.json'),
  上海市: () => import('china-geojson/src/geojson/shang_hai_geo.json'),
  重庆市: () => import('china-geojson/src/geojson/chong_qing_geo.json'),
  河北省: () => import('china-geojson/src/geojson/he_bei_geo.json'),
  山西省: () => import('china-geojson/src/geojson/shan_xi_2_geo.json'),
  辽宁省: () => import('china-geojson/src/geojson/liao_ning_geo.json'),
  吉林省: () => import('china-geojson/src/geojson/ji_lin_geo.json'),
  黑龙江省: () => import('china-geojson/src/geojson/hei_long_jiang_geo.json'),
  江苏省: () => import('china-geojson/src/geojson/jiang_su_geo.json'),
  浙江省: () => import('china-geojson/src/geojson/zhe_jiang_geo.json'),
  安徽省: () => import('china-geojson/src/geojson/an_hui_geo.json'),
  福建省: () => import('china-geojson/src/geojson/fu_jian_geo.json'),
  江西省: () => import('china-geojson/src/geojson/jiang_xi_geo.json'),
  山东省: () => import('china-geojson/src/geojson/shan_dong_geo.json'),
  河南省: () => import('china-geojson/src/geojson/he_nan_geo.json'),
  湖北省: () => import('china-geojson/src/geojson/hu_bei_geo.json'),
  湖南省: () => import('china-geojson/src/geojson/hu_nan_geo.json'),
  广东省: () => import('china-geojson/src/geojson/guang_dong_geo.json'),
  海南省: () => import('china-geojson/src/geojson/hai_nan_geo.json'),
  四川省: () => import('china-geojson/src/geojson/si_chuan_geo.json'),
  贵州省: () => import('china-geojson/src/geojson/gui_zhou_geo.json'),
  云南省: () => import('china-geojson/src/geojson/yun_nan_geo.json'),
  陕西省: () => import('china-geojson/src/geojson/shan_xi_1_geo.json'),
  甘肃省: () => import('china-geojson/src/geojson/gan_su_geo.json'),
  青海省: () => import('china-geojson/src/geojson/qing_hai_geo.json'),
  台湾省: () => import('china-geojson/src/geojson/tai_wan_geo.json'),
  内蒙古自治区: () => import('china-geojson/src/geojson/nei_meng_gu_geo.json'),
  广西壮族自治区: () => import('china-geojson/src/geojson/guang_xi_geo.json'),
  西藏自治区: () => import('china-geojson/src/geojson/xi_zang_geo.json'),
  宁夏回族自治区: () => import('china-geojson/src/geojson/ning_xia_geo.json'),
  新疆维吾尔自治区: () => import('china-geojson/src/geojson/xin_jiang_geo.json'),
  香港特别行政区: () => import('china-geojson/src/geojson/xiang_gang_geo.json'),
  澳门特别行政区: () => import('china-geojson/src/geojson/ao_men_geo.json'),
};

/**
 * 加载全国边界 GeoJSON。
 *
 * @returns 全国 GeoJSON
 */
export async function loadChinaGeoJson(): Promise<unknown> {
  const mod = (await import('china-geojson/src/geojson/china.json')) as { default?: unknown };
  return mod.default ?? mod;
}

/**
 * 按省名加载省级边界 GeoJSON。
 *
 * @param province 省名，可为全称或简称
 * @returns 省 GeoJSON；未收录该省时返回 null
 */
export async function loadProvinceGeoJson(province: string): Promise<unknown | null> {
  const name = normalizeProvinceName(province);
  const cached = provinceCache.get(name);
  if (cached) return cached;

  const loader = PROVINCE_FILE[name];
  if (!loader) return null;

  try {
    const mod = await loader();
    const data = mod.default ?? mod;
    provinceCache.set(name, data);
    return data;
  } catch {
    return null;
  }
}

