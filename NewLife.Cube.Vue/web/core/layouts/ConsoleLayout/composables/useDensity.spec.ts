import { beforeEach, describe, expect, it } from 'vitest';
import { DENSITY_STORAGE_KEY, useDensity } from './useDensity';

describe('ConsoleLayout 密度', () => {
  beforeEach(() => {
    localStorage.removeItem(DENSITY_STORAGE_KEY);
  });

  it('紧凑档映射为 small', () => {
    const { density, elSize, setDensity } = useDensity();
    setDensity('compact');

    expect(density.value).toBe('compact');
    expect(elSize.value).toBe('small');
    expect(document.documentElement.getAttribute('data-density')).toBe('compact');
  });

  it('适中和宽松档映射为 default 和 large', () => {
    const { elSize, setDensity } = useDensity();

    setDensity('medium');
    expect(elSize.value).toBe('default');
    setDensity('loose');
    expect(elSize.value).toBe('large');
  });

  it('切换档位会持久化到 localStorage', () => {
    const { setDensity } = useDensity();
    setDensity('loose');

    expect(localStorage.getItem(DENSITY_STORAGE_KEY)).toBe('loose');
  });
});
