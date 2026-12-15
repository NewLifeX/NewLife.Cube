import { readonly, ref } from 'vue';

export type CubeDisplayDensity = 'compact' | 'medium' | 'comfortable';
const d = ref<CubeDisplayDensity>('medium');
export const DENSITY_HEIGHTS: Record<CubeDisplayDensity, string> = {
  compact: '44px',
  medium: 'var(--cube-table-row-height, 58px)',
  comfortable: '72px',
};
const levels: CubeDisplayDensity[] = ['compact', 'medium', 'comfortable'];
const key = 'cube-display-density';
const density = d;
export const parseDensity = (value: unknown): CubeDisplayDensity => levels.includes(value as CubeDisplayDensity) ? value as CubeDisplayDensity : 'medium';
function write(value: unknown): void {
  const normalized = parseDensity(value);
  density.value = normalized;
  if (typeof document !== 'undefined' && document.documentElement) document.documentElement.dataset.cubeDensity = normalized;
}
export function initDensity(): () => void {
  if (typeof document === 'undefined') return () => undefined;
  const root = document.documentElement;
  const previous = root.dataset.cubeDensity;
  let saved: unknown;
  try { saved = localStorage.getItem(key); } catch { saved = undefined; }
  write(saved);
  return () => {
    density.value = 'medium';
    if (previous === undefined) delete root.dataset.cubeDensity;
    else root.dataset.cubeDensity = previous;
  };
}
export function setDensity(value: unknown, persist = true): void {
  const normalized = parseDensity(value);
  write(normalized);
  if (persist) {
    try { localStorage.setItem(key, normalized); } catch { /* storage can be unavailable */ }
  }
}
export function applyDensity(target: HTMLElement | null, value?: unknown): () => void {
  if (!target) return () => undefined;
  const previous = target.dataset.cubeDensity;
  target.dataset.cubeDensity = parseDensity(value ?? density.value);
  return () => {
    if (previous === undefined) delete target.dataset.cubeDensity;
    else target.dataset.cubeDensity = previous;
  };
}
export { d as density };
