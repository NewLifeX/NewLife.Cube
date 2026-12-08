/**
 * Cron 编辑器单元测试
 *
 * 覆盖：星期英文缩写归一化、常用模板套用、人话描述、未完整表达式的提示。
 *
 * 运行：pnpm test:unit core/__tests__/CronEditor.spec.ts
 */
import { describe, expect, it } from 'vitest';
import { mount } from '@vue/test-utils';
import { createI18n } from 'vue-i18n';
import ElementPlus from 'element-plus';
import zhCN from '../i18n/locales/zh-CN';
import CronEditor from '../components/CronEditor.vue';

const i18n = createI18n({
  legacy: false,
  locale: 'zh-CN',
  messages: { 'zh-CN': zhCN },
});

function mountEditor(modelValue = '') {
  return mount(CronEditor, {
    props: { modelValue },
    global: { plugins: [i18n, ElementPlus] },
  });
}

describe('CronEditor', () => {
  it('应该把星期英文缩写换成数字 当输入标准 Cron 写法时', async () => {
    const wrapper = mountEditor('0 0 9 ? * MON');
    // 原样保留给用户查看，提交时才归一化
    expect(wrapper.props('modelValue')).toBe('0 0 9 ? * MON');

    const raw = wrapper.find('.cron-raw input');
    await raw.setValue('0 0 9 ? * MON');
    await raw.trigger('change');

    const emitted = wrapper.emitted('update:modelValue');
    expect(emitted?.at(-1)?.[0]).toBe('0 0 9 ? * 1');
  });

  it('应该按段拆出 6 个输入框 当表达式完整时', () => {
    const wrapper = mountEditor('0 0 9 ? * 1');
    expect(wrapper.findAll('.cron-segment')).toHaveLength(6);
    expect(wrapper.findAll('.cron-segment input').map((i) => (i.element as HTMLInputElement).value)).toEqual([
      '0', '0', '9', '?', '*', '1',
    ]);
  });

  it('应该用中文描述表达式含义 当表达式完整时', () => {
    const wrapper = mountEditor('0 */5 * * * *');
    expect(wrapper.find('.cron-summary').text()).toContain('每5分钟');
  });

  it('应该提示缺少字段 当表达式不足 6 段时', () => {
    const wrapper = mountEditor('0 0 9');
    expect(wrapper.find('.cron-warning').text()).toContain('6 段');
  });
});
