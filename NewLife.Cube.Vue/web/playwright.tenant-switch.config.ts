import { defineConfig } from '@playwright/test';

/**
 * 租户切换隔离验证配置：只跑 mock 用例，不依赖后端、数据库或既有认证状态。
 * 独立端口与输出目录，避免与常规 E2E / 组件测试互相污染。
 */
export default defineConfig({
  testDir: './e2e-mock',
  testMatch: 'tenant-switch.spec.ts',
  workers: 1,
  reporter: 'list',
  outputDir: '../../.temp/tenant-switch-mock/results',
  use: {
    baseURL: 'http://127.0.0.1:5199',
    browserName: 'chromium',
    channel: 'chrome',
  },
  webServer: {
    command: 'pnpm dev --host 127.0.0.1 --port 5199 --strictPort',
    url: 'http://127.0.0.1:5199',
    reuseExistingServer: false,
    timeout: 120_000,
  },
});
