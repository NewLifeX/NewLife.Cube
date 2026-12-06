import { describe, expect, it } from 'vitest';
import { formSnapshot, isFormDirty } from '../formLeave';

describe('formLeave', () => {
  it('应该忽略键顺序并识别修改', () => {
    const base = formSnapshot({ b: 1, a: 'x' });
    expect(formSnapshot({ a: 'x', b: 1 })).toBe(base);
    expect(isFormDirty({ a: 'y', b: 1 }, base)).toBe(true);
  });
});
