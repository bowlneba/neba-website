import { defineConfig, devices } from '@playwright/test';

/**
 * Playwright E2E Test Configuration
 *
 * Prerequisites:
 * - Local: Start Aspire manually before running tests (dotnet run --project src/Neba.AppHost)
 * - CI: Server is started in a separate workflow step
 *
 * @see https://playwright.dev/docs/test-configuration
 */
export default defineConfig({
  testDir: './tests/e2e',
  /* docs-screenshots/ generates docs/help/ images (see playwright.docs.config.ts) — it's a
   * documentation task, not a correctness check, so it must never run as part of this suite. */
  testIgnore: '**/docs-screenshots/**',
  /* Run tests in files in parallel */
  fullyParallel: true,
  /* Fail the build on CI if you accidentally left test.only in the source code */
  forbidOnly: !!process.env.CI,
  /* Retry on CI only */
  retries: process.env.CI ? 1 : 0,
  /* Two workers on CI: the ubuntu-latest runner has 4 vCPUs and shares them with the website and mock API */
  workers: process.env.CI ? 2 : undefined,
  /* Fail fast with a report instead of hitting the job timeout and losing it */
  globalTimeout: process.env.CI ? 25 * 60 * 1000 : undefined,
  /* Reporter to use. CI also prints each test with its duration so slow ones show in the job log. */
  reporter: process.env.CI
    ? [['list'], ['html', { open: 'never' }]]
    : [['html', { open: 'never' }]],
  /* Shared settings for all the projects below */
  use: {
    /* Base URL to use in actions like `await page.goto('/')` */
    baseURL: process.env.PLAYWRIGHT_BASE_URL || 'http://localhost:5200',

    /* The site runs over plain HTTP: over HTTPS with the self-signed dev cert, WebKit on Linux CI ran
     * Blazor interactions ~5x slower than Chrome. Kept so a PLAYWRIGHT_BASE_URL override can be HTTPS. */
    ignoreHTTPSErrors: true,

    /* Collect trace when retrying the failed test */
    trace: 'on-first-retry',
  },

  /* Configure projects for major browsers */
  projects: [
    {
      name: 'chrome',
      use: { ...devices['Desktop Chrome'] },
    },
    {
      name: 'mobile-chrome',
      use: { ...devices['Pixel 5'] },
    },
    {
      name: 'mobile-safari',
      /* WebKit on Linux CI is slow to paint: single clicks have taken 4-10s there. */
      timeout: process.env.CI ? 60 * 1000 : undefined,
      use: { ...devices['iPhone 12'] },
    },
  ],

  /* Start mock API server and website before running tests */
  webServer: [
    {
      command: 'node --import tsx/esm tests/e2e/mock-api/mock-api-server-runner.ts',
      url: 'http://localhost:5151/health',
      reuseExistingServer: !process.env.CI,
      timeout: 30 * 1000,
      stdout: 'pipe',
      stderr: 'pipe',
    },
    {
      command:
        'NebaApi__BaseUrl=http://localhost:5151 AzureMaps__SubscriptionKey=mock-key-for-e2e FeatureManagement__SquadScores_Singles=true dotnet run --project src/Neba.Website.Server --urls http://localhost:5200',
      url: 'http://localhost:5200',
      reuseExistingServer: !process.env.CI,
      timeout: 120 * 1000,
      stdout: 'pipe',
      stderr: 'pipe',
      ignoreHTTPSErrors: true,
    },
  ],
});
