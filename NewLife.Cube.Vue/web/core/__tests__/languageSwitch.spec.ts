import { mount } from '@vue/test-utils';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import ElementPlus from 'element-plus';
import LanguageSwitch from '../components/LanguageSwitch.vue';

const h = vi.hoisted(() => ({
  /** 模拟 /Cube/Site 返回的站点配置 */
  config: null as Record<string, unknown> | null,
}));

vi.mock('../stores/site', () => ({
  useSiteStore: () => ({
    get config() {
      return h.config;
    },
  }),
}));

function mountSwitch() {
  return mount(LanguageSwitch, { global: { plugins: [ElementPlus] } });
}

describe('LanguageSwitch — 语言切换入口显隐', () => {
  beforeEach(() => {
    h.config = { name: 'Cube' };
  });

  it('站点未配置时默认显示入口', () => {
    expect(mountSwitch().find('.language-switch').exists()).toBe(true);
  });

  it('站点允许切换语言时显示入口', () => {
    h.config = { language: { allowSwitch: true } };
    expect(mountSwitch().find('.language-switch').exists()).toBe(true);
  });

  it('站点锁定语言时隐藏入口', () => {
    h.config = { language: { locked: true } };
    expect(mountSwitch().find('.language-switch').exists()).toBe(false);
  });

  it('站点关闭语言切换时隐藏入口', () => {
    h.config = { language: { allowSwitch: false } };
    expect(mountSwitch().find('.language-switch').exists()).toBe(false);
  });
});
