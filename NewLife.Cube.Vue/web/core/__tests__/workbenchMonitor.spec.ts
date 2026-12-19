/**
 * WorkbenchMonitor 组件测试
 *
 * 验证监控图渲染与悬停读数：坐标轴、两条曲线、面积填充、指针进入后显示最近点读数。
 * 运行：pnpm test:unit core/__tests__/workbenchMonitor.spec.ts
 */
import { describe, it, expect, vi } from 'vitest';
import { mount } from '@vue/test-utils';
import { nextTick } from 'vue';
import ElementPlus from 'element-plus';
import WorkbenchMonitor from '../pages/workbench/WorkbenchMonitor.vue';
import type { MonitorPoint } from '../types/workbench';
import { testI18n } from './helpers/i18n';

const points: MonitorPoint[] = [
  { label: '10:00:00', cpu: 20, memory: 60, memUsed: 512, memTotal: 1024 },
  { label: '10:05:00', cpu: 40, memory: 70, memUsed: 512, memTotal: 1024 },
  { label: '10:10:00', cpu: 80, memory: 50, memUsed: 512, memTotal: 1024 },
];

function mountMonitor() {
  return mount(WorkbenchMonitor, {
    props: { points, seconds: 5 },
    global: { plugins: [ElementPlus, testI18n] },
  });
}

describe('WorkbenchMonitor — 监控图与悬停读数', () => {
  it('渲染图例、坐标轴、两条曲线与两块面积填充', () => {
    const wrapper = mountMonitor();
    const monitor = wrapper.find('[data-cy="workbench-monitor"]');

    expect(monitor.text()).toContain('CPU');
    expect(monitor.text()).toContain('内存');
    expect(monitor.text()).toContain('100%');
    expect(monitor.text()).toContain('0%');
    expect(monitor.text()).toContain('10:00:00');
    expect(wrapper.findAll('path.wb-chart-line')).toHaveLength(2);
    expect(wrapper.findAll('path.wb-chart-area')).toHaveLength(2);
    expect(wrapper.find('.wb-chart-svg').attributes('aria-label')).toBe('CPU 与内存使用率曲线');

    wrapper.unmount();
  });

  it('指针悬停显示最近点读数，离开后隐藏', async () => {
    const wrapper = mountMonitor();
    const hover = wrapper.find('.wb-chart-hover');
    vi.spyOn(hover.element as HTMLElement, 'getBoundingClientRect').mockReturnValue({
      x: 0,
      y: 0,
      top: 0,
      left: 0,
      right: 100,
      bottom: 100,
      width: 100,
      height: 100,
      toJSON: () => ({}),
    } as DOMRect);

    const moveTo = async (clientX: number) => {
      hover.element.dispatchEvent(new MouseEvent('pointermove', { bubbles: true, clientX }));
      await nextTick();
    };

    await moveTo(50);

    const tooltip = wrapper.find('.wb-chart-tooltip');
    expect(tooltip.exists()).toBe(true);
    expect(tooltip.text()).toContain('10:05:00');
    expect(tooltip.text()).toContain('CPU');
    expect(tooltip.text()).toContain('40%');
    expect(tooltip.text()).toContain('70%');
    expect(wrapper.find('.wb-chart-guide').exists()).toBe(true);
    expect(wrapper.findAll('.wb-chart-hover-dot')).toHaveLength(2);

    await moveTo(100);
    expect(wrapper.find('.wb-chart-tooltip').text()).toContain('10:10:00');

    await hover.trigger('pointerleave');
    expect(wrapper.find('.wb-chart-tooltip').exists()).toBe(false);

    wrapper.unmount();
  });
});
