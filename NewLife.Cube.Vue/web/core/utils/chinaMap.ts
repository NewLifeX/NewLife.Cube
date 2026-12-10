/**
 * 离线中国地图的加载入口
 *
 * 省份名归一与地图 option 组装的通用逻辑已上收到 @newlifex/cube（各皮肤同一份口径），
 * 本文件只保留宿主相关部分：GeoJSON 从哪个包加载、按省缓存的边界请求。
 * 为兼容既有引用，省份名归一相关函数在此重新导出。
 */
export {
  CHINA_MAP_NAME,
  PROVINCE_FULL_NAMES,
  toProvinceShortName,
  normalizeProvinceName,
} from '@newlifex/cube';
import { normalizeProvinceName } from '@newlifex/cube';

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

