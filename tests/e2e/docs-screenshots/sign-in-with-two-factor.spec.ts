import { test, expect } from '@playwright/test';
import path from 'node:path';

import { enterPassword, resetTwoFactorUser, twoFactorUser } from '../fixtures/two-factor-sign-in';

/**
 * Generates the screenshot embedded in docs/help/sign-in-with-two-factor.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * Stops at the code step, so nothing changes.
 */

const outDir = path.join('docs', 'help', 'images', 'sign-in-with-two-factor');

test.describe('sign-in-with-two-factor help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('code step', async ({ page }, testInfo) => {
    const user = twoFactorUser('on', testInfo);
    await resetTwoFactorUser(page, user.userId);
    await page.goto('/account/login');
    await enterPassword(page, user.email);
    await expect(page.getByRole('heading', { name: 'Enter your code' })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'code-step.png') });
  });
});
