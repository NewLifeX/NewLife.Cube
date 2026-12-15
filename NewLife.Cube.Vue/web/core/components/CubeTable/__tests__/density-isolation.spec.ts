import { beforeEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { density, initDensity, setDensity, applyDensity } from '../useCubeDisplayDensity';

beforeEach(() => {
  localStorage.clear();
  initDensity();
  setDensity('medium', false);
});
describe('列表密度状态隔离', () => {
  it('主动切换时持久化并同步根节点档位', () => {
    setDensity('compact');
    expect(density.value).toBe('compact');
    expect(document.documentElement.dataset.cubeDensity).toBe('compact');
    expect(localStorage.getItem('cube-display-density')).toBe('compact');
  });
  it('非法存储降级为适中且初始化不改写原值', () => {
    localStorage.setItem('cube-display-density', 'broken');
    const restore = initDensity();
    expect(density.value).toBe('medium');
    expect(localStorage.getItem('cube-display-density')).toBe('broken');
    restore();
  });
  it('控件作用域恢复时保留原有档位', async () => {
    const root = document.createElement('div');
    root.dataset.cubeDensity = 'legacy';
    const restore = applyDensity(root, 'compact');
    expect(root.dataset.cubeDensity).toBe('compact');
    restore();
    expect(root.dataset.cubeDensity).toBe('legacy');
    await nextTick();
  });
});
