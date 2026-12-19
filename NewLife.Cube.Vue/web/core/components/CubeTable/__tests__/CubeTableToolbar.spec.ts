/**
 * `CubeTableToolbar`（合并工具栏）组件测试
 *
 * 钉住：操作/指标/视图控制在同一行；插槽转发；无内容不渲染。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableToolbar.spec.ts
 */
import './domShims';
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import CubeTableToolbar from '../CubeTableToolbar.vue';
import { makeFakeActions, makeFakeCtx, type FakeCtxOptions } from './fakeCtx';
import type { CubeToolbarFlags, CubeTableMetric } from '../types';
import { testI18n } from '../../../__tests__/helpers/i18n';

interface MountOptions extends FakeCtxOptions {
  flags?: CubeToolbarFlags;
  metrics?: CubeTableMetric[];
  showRefresh?: boolean;
  showColumnSetting?: boolean;
  slots?: Record<string, string>;
}

function mountToolbar(options: MountOptions = {}) {
  const ctx = makeFakeCtx(options);
  const actions = makeFakeActions();
  const wrapper = mount(CubeTableToolbar, {
    props: {
      ctx,
      actions,
      flags: options.flags ?? {},
      metrics: options.metrics ?? [],
      showRefresh: options.showRefresh ?? true,
      showColumnSetting: options.showColumnSetting ?? false,
    },
    slots: options.slots ?? {},
    global: { plugins: [ElementPlus, testI18n] },
  });
  return { wrapper, ctx, actions };
}

describe('CubeTableToolbar 结构', () => {
  it('应该把操作、指标、视图控制放在同一行', () => {
    const { wrapper } = mountToolbar({
      metrics: [{ label: '设备总数', value: 128 }],
    });

    const toolbar = wrapper.find('.ctt');
    expect(toolbar.exists()).toBe(true);
    expect(toolbar.find('.cta.cta--inline').exists()).toBe(true);
    expect(toolbar.find('.ctm-metrics').text()).toContain('设备总数');
    expect(toolbar.find('[data-role="advanced"]').exists()).toBe(true);
    expect(toolbar.find('.ctt-controls').exists()).toBe(true);
  });

  it('应该转发业务操作/指标/工具插槽', () => {
    const { wrapper } = mountToolbar({
      slots: {
        actions: '<button class="biz">业务</button>',
        metrics: '<span class="my-metric">自定义指标</span>',
        'toolbar-extra': '<button class="extra">图表</button>',
        'column-setting': '<button class="cols">设置列</button>',
      },
    });

    expect(wrapper.find('.cta-left .biz').exists()).toBe(true);
    expect(wrapper.find('.ctm-metrics .my-metric').exists()).toBe(true);
    expect(wrapper.find('.ctt-controls .extra').exists()).toBe(true);
    expect(wrapper.find('.ctt-controls .cols').exists()).toBe(true);
  });

  it('应该隐藏高级菜单 当页面显式关闭时', () => {
    const { wrapper } = mountToolbar({ flags: { advanced: false } });
    expect(wrapper.find('[data-role="advanced"]').exists()).toBe(false);
    // 关闭高级菜单同时收起其承载的导出入口，避免「关掉高级仍留导出」的文档口径漂移
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
  });

  it('应该把工具插槽排在设置列左侧、高级菜单排在最后', () => {
    const { wrapper } = mountToolbar({
      slots: {
        'toolbar-extra': '<button class="chart">图表</button>',
        'column-setting': '<button class="cols">设置列</button>',
      },
    });

    const controls = wrapper.find('.ctt-controls').element;
    const chart = controls.querySelector('.chart');
    const advanced = controls.querySelector('[data-role="advanced"]');
    const exportButton = controls.querySelector('[data-role="toolbar-export"]');
    const cols = controls.querySelector('.cols');
    expect(chart).not.toBeNull();
    expect(advanced).not.toBeNull();
    expect(exportButton).not.toBeNull();
    expect(cols).not.toBeNull();
    expect(chart!.compareDocumentPosition(advanced!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(chart!.compareDocumentPosition(cols!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(cols!.compareDocumentPosition(exportButton!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(exportButton!.compareDocumentPosition(advanced!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('应该把内联卡片主题插槽渲染在操作按钮之后、右侧控件之前', () => {
    const { wrapper } = mountToolbar({
      slots: { 'inline-cards': '<span class="inline-card">指标卡</span>' },
    });

    expect(wrapper.find('.ctt-actions .cta-left').exists()).toBe(true);
    expect(wrapper.find('.ctt-actions .inline-card').exists()).toBe(true);
    expect(wrapper.find('.ctt-controls .inline-card').exists()).toBe(false);
  });

  it('应该整行不渲染 当没有任何操作、指标与控制时', () => {
    const { wrapper } = mountToolbar({
      flags: { add: false, advanced: false, exportFile: false },
      showRefresh: false,
      showColumnSetting: false,
    });
    expect(wrapper.find('.ctt').exists()).toBe(false);
  });

  it('应该渲染导出快捷按钮并调用导出动作 当有导出能力时', async () => {
    const { wrapper, actions } = mountToolbar();
    const exportButton = wrapper.find('[data-role="toolbar-export"]');
    expect(exportButton.exists()).toBe(true);
    await exportButton.trigger('click');
    expect(actions.exportNow).toHaveBeenCalled();
  });

  it('应该隐藏导出快捷按钮 当页面关闭导出时', () => {
    const { wrapper } = mountToolbar({ flags: { exportFile: false } });
    expect(wrapper.find('[data-role="toolbar-export"]').exists()).toBe(false);
  });
});
