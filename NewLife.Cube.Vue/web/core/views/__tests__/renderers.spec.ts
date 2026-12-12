import { describe, expect, it } from 'vitest';
import { DEFAULT_RENDERER, resolveRenderer, supportedRenderers } from '../components/renderers';

describe('渲染器注册表', () => {
  it('默认渲染器是 echarts', () => {
    expect(DEFAULT_RENDERER).toBe('echarts');
  });

  it('缺省或空串回落到默认渲染器', () => {
    expect(resolveRenderer(undefined)).not.toBeNull();
    expect(resolveRenderer('')).not.toBeNull();
    expect(resolveRenderer('   ')).not.toBeNull();
  });

  it('已登记的名字能解析出组件', () => {
    expect(resolveRenderer('echarts')).not.toBeNull();
    expect(resolveRenderer('antv')).not.toBeNull();
  });

  it('大小写不敏感', () => {
    expect(resolveRenderer('ECharts')).not.toBeNull();
    expect(resolveRenderer('ANTV')).not.toBeNull();
  });

  it('未登记的名字返回 null，由调用方显示「不支持的渲染器」', () => {
    expect(resolveRenderer('datav')).toBeNull();
    expect(resolveRenderer('unknown-lib')).toBeNull();
  });

  it('支持列表与注册表一致', () => {
    expect(supportedRenderers().sort()).toEqual(['antv', 'echarts']);
  });
});
