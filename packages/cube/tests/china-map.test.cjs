// 离线中国地图名称归一与 option 组装单测（node:test + 已构建 dist）
const { test } = require('node:test');
const assert = require('node:assert/strict');
const {
  CHINA_MAP_NAME,
  PROVINCE_FULL_NAMES,
  toProvinceShortName,
  normalizeProvinceName,
  isMapSeries,
  isGeoScatterSeries,
  normalizeMapOption,
  isMapChartEmpty,
} = require('../dist/index.cjs');

test('别名表覆盖 34 个省级行政区', () => {
  assert.equal(Object.keys(PROVINCE_FULL_NAMES).length, 34);
  assert.equal(PROVINCE_FULL_NAMES['内蒙古'], '内蒙古自治区');
  assert.equal(CHINA_MAP_NAME, 'china');
});

test('toProvinceShortName: 全称转简称', () => {
  assert.equal(toProvinceShortName('广东省'), '广东');
  assert.equal(toProvinceShortName('内蒙古自治区'), '内蒙古');
  assert.equal(toProvinceShortName('新疆维吾尔自治区'), '新疆');
  assert.equal(toProvinceShortName('香港特别行政区'), '香港');
  assert.equal(toProvinceShortName('北京市'), '北京');
});

test('toProvinceShortName: 简称与空值原样返回', () => {
  assert.equal(toProvinceShortName('广东'), '广东');
  assert.equal(toProvinceShortName(''), '');
  assert.equal(toProvinceShortName(null), '');
  assert.equal(toProvinceShortName(undefined), '');
  // 非省级名称只去后缀
  assert.equal(toProvinceShortName('某某市'), '某某');
});

test('normalizeProvinceName: 简称补成全称', () => {
  assert.equal(normalizeProvinceName('广东'), '广东省');
  assert.equal(normalizeProvinceName('内蒙古'), '内蒙古自治区');
  assert.equal(normalizeProvinceName('广东  '), '广东省');
  // 已是全称时保持
  assert.equal(normalizeProvinceName('广东省'), '广东省');
  // 无法识别时原样
  assert.equal(normalizeProvinceName('某地'), '某地');
  assert.equal(normalizeProvinceName(''), '');
});

test('toProvinceShortName 与 normalizeProvinceName 互为往返', () => {
  for (const short of Object.keys(PROVINCE_FULL_NAMES)) {
    const full = PROVINCE_FULL_NAMES[short];
    assert.equal(toProvinceShortName(full), short, `全称 ${full} 应转成 ${short}`);
    assert.equal(normalizeProvinceName(short), full, `简称 ${short} 应转成 ${full}`);
  }
});

test('isMapSeries / isGeoScatterSeries 只认结构', () => {
  assert.equal(isMapSeries({ type: 'map' }), true);
  assert.equal(isMapSeries({ type: 'line' }), false);
  assert.equal(isMapSeries(null), false);
  assert.equal(isGeoScatterSeries({ type: 'scatter', coordinateSystem: 'geo' }), true);
  assert.equal(isGeoScatterSeries({ type: 'scatter' }), false);
  assert.equal(isGeoScatterSeries(undefined), false);
});

test('normalizeMapOption: 非地图 option 原引用返回', () => {
  const plain = { series: [{ type: 'line', data: [1, 2] }] };
  assert.equal(normalizeMapOption(plain), plain);
  const noSeries = { title: { text: 'x' } };
  assert.equal(normalizeMapOption(noSeries), noSeries);
});

test('normalizeMapOption: 地名转简称并补 geo 组件', () => {
  const option = {
    series: [
      { type: 'map', map: 'china', data: [{ name: '广东省', value: 3 }, { name: '内蒙古自治区', value: 1 }] },
    ],
  };
  const out = normalizeMapOption(option);

  assert.equal(out.geo.map, CHINA_MAP_NAME);
  assert.equal(out.geo.roam, true);
  assert.deepEqual(
    out.series[0].data.map((d) => d.name),
    ['广东', '内蒙古'],
  );
  // 地图系列改为复用 geo，避免被画两遍
  assert.equal(out.series[0].geoIndex, 0);
  assert.equal(out.series[0].map, CHINA_MAP_NAME);
});

test('normalizeMapOption: 保留散点系列并让它们落到同一个 geo', () => {
  const option = {
    series: [
      { type: 'map', data: [{ name: '北京', value: 2 }] },
      { type: 'scatter', coordinateSystem: 'geo', data: [[116.4, 39.9, 5]] },
    ],
  };
  const out = normalizeMapOption(option);

  assert.equal(out.series.length, 2);
  assert.equal(out.series[1].type, 'scatter');
  // 散点系列不改写，靠 geo 组件拿坐标系
  assert.equal(out.series[1].coordinateSystem, 'geo');
  assert.equal(out.series[1].geoIndex, undefined);
});

test('normalizeMapOption: 未给 zoom 时用默认值，给了则沿用', () => {
  const base = { series: [{ type: 'map', data: [] }] };
  assert.equal(normalizeMapOption(base).geo.zoom, 1.2);
  assert.equal(normalizeMapOption({ series: [{ type: 'map', zoom: 2, data: [] }] }).geo.zoom, 2);
});

test('isMapChartEmpty: 无数据、全零、含数组值', () => {
  assert.equal(isMapChartEmpty({}), true);
  assert.equal(isMapChartEmpty({ series: [] }), true);
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [] }] }), true);
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [{ value: 0 }, { value: 0 }] }] }), true);
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [{ value: 0 }, { value: 2 }] }] }), false);
});

test('isMapChartEmpty: 数组值取数值元素判断', () => {
  // 地图系列的数据不会用经纬度数组，遇到数组退化为首元素判断（对齐各皮肤既有实现）
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [{ value: [0, 1] }] }] }), true);
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [{ value: [7] }] }] }), false);
  assert.equal(isMapChartEmpty({ series: [{ type: 'map', data: [{ value: [] }] }] }), true);
  assert.equal(
    isMapChartEmpty({
      series: [
        {
          type: 'map',
          data: [
            { value: [0] },
            { value: [3] },
          ],
        },
      ],
    }),
    false,
  );
});
