import type { EnvConfig } from '@newlifex/cube-vue/core/configure/types';

export const config: EnvConfig = {
  request: {
    baseUrl: import.meta.env.VITE_API_URL || 'http://127.0.0.1:5050/api',
    timeout: 30000,
  },
};
