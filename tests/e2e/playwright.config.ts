import { defineConfig, devices } from '@playwright/test';

/**
 * BASE_URL  – storefront URL (default local `ng serve`).
 * API_URL   – gateway URL for direct API calls (default: BASE_URL, where the dev server proxies /api).
 * CHAOS_KEY – X-Chaos-Key for the warehouse chaos switch (default local-chaos).
 */
const baseURL = process.env.BASE_URL ?? 'http://localhost:4200';
const isCI = !!process.env.CI;

export default defineConfig({
  testDir: './tests',
  timeout: 60_000,
  expect: { timeout: 10_000 },
  fullyParallel: false,
  workers: 1,
  forbidOnly: isCI,
  retries: isCI ? 2 : 0,
  reporter: isCI
    ? [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }], ['junit', { outputFile: 'test-results/junit.xml' }]]
    : [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL,
    locale: 'sk-SK',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
