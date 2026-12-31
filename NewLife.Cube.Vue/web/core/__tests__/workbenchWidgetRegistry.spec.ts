import { defineComponent } from 'vue';
import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  clearWorkbenchWidgetRenderers,
  getWorkbenchWidgetRenderer,
  registerWorkbenchWidget,
} from '../pages/workbench/widgetRegistry';

describe('workbenchWidgetRegistry', () => {
  afterEach(() => {
    clearWorkbenchWidgetRenderers();
    vi.restoreAllMocks();
  });

  it('注册后按部件名返回业务渲染器', () => {
    const component = defineComponent({ name: 'OrderSummaryCard' });

    expect(registerWorkbenchWidget('BizOrderSummary', component)).toBe(true);
    expect(getWorkbenchWidgetRenderer('BizOrderSummary')).toBe(component);
  });

  it('重复注册保留首次组件并告警', () => {
    const first = defineComponent({ name: 'FirstCard' });
    const second = defineComponent({ name: 'SecondCard' });
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined);

    expect(registerWorkbenchWidget('BizOrderSummary', first)).toBe(true);
    expect(registerWorkbenchWidget('bizordersummary', second)).toBe(false);
    expect(getWorkbenchWidgetRenderer('BizOrderSummary')).toBe(first);
    expect(warn).toHaveBeenCalledWith('[Workbench widget] Duplicate renderer registration: bizordersummary');
  });

  it('未注册部件返回空', () => {
    expect(getWorkbenchWidgetRenderer('MissingWidget')).toBeNull();
  });

  it('系统部件不允许被业务渲染器覆盖', () => {
    const component = defineComponent({ name: 'OverrideProfile' });
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined);

    expect(registerWorkbenchWidget('profile', component)).toBe(false);
    expect(getWorkbenchWidgetRenderer('Profile')).toBeNull();
    expect(warn).toHaveBeenCalledWith('[Workbench widget] System widget cannot be overridden by a business renderer: profile');
  });
});
