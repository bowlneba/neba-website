import { randomUUID } from 'node:crypto';

import { test } from '@playwright/test';

const MOCK_API = 'http://localhost:5151';

/**
 * Runs this file's tests one at a time across every worker and browser project. One mock server serves them all, so
 * call this at the top of a file whose tests force failures or delays, or change data, that its other tests read.
 * Other files still run beside it. Call it before the file's other hooks, so they run while the lock is held.
 */
export function useMockLock(name: string): void {
  const owner = randomUUID();
  const query = `name=${name}&owner=${owner}`;

  test.beforeEach(async ({ page }, testInfo) => {
    // The wait for other holders must not use up the test's own time.
    const timeout = testInfo.timeout;
    testInfo.setTimeout(0);
    const started = Date.now();
    await page.request.post(`${MOCK_API}/__mock/lock?${query}`, { timeout: 5 * 60 * 1000 });
    testInfo.setTimeout(timeout + (Date.now() - started));
  });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/unlock?${query}`);
  });
}
