import { ref, watchEffect } from 'vue';

/**
 * 表单打开方式。
 *
 * - `drawer`：右侧抽屉，保留列表上下文（默认推荐）；
 * - `modal`：居中弹窗，适合字段较少、一次只处理一条的场景。
 *
 * 站点管理员在设置中心统一选择；确认框、删除二次确认不受此设置影响。
 * 这里保存当前浏览器的有效值，后续接入站点配置时只需替换读写实现。
 */
export type FormSurface = 'drawer' | 'modal';

/** 浏览器本地存储键。 */
export const FORM_SURFACE_KEY = 'cube-form-surface';

function readFormSurface(): FormSurface {
  if (typeof localStorage === 'undefined') return 'drawer';
  try {
    return localStorage.getItem(FORM_SURFACE_KEY) === 'modal' ? 'modal' : 'drawer';
  } catch {
    return 'drawer';
  }
}

const formSurface = ref<FormSurface>(readFormSurface());

watchEffect(() => {
  if (typeof localStorage === 'undefined') return;
  try {
    localStorage.setItem(FORM_SURFACE_KEY, formSurface.value);
  } catch {
    // 隐私模式或存储不可用时只使用本次会话内的值。
  }
});

/** 表单打开方式组合式函数。 */
export function useFormSurface() {
  function setFormSurface(value: FormSurface) {
    formSurface.value = value === 'modal' ? 'modal' : 'drawer';
  }

  return { formSurface, setFormSurface };
}
