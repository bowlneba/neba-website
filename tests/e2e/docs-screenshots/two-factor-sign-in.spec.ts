import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

import { enterPassword, resetTwoFactorUser, twoFactorUser } from '../fixtures/two-factor-sign-in';
import { MOCK_TWO_FACTOR_APP_CODE, MOCK_TWO_FACTOR_PASSWORD } from '../mock-api/mock-two-factor';

/**
 * Generates the screenshots embedded in docs/help/two-factor-sign-in.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * Every key and recovery code shown is made up by the mock API, and the mock user is reset first.
 */

const outDir = path.join('docs', 'help', 'images', 'two-factor-sign-in');

async function waitForDropdownAnimation(page: Page): Promise<void> {
  await page.locator('.account-dropdown').evaluate(async (el) => {
    await Promise.all(el.getAnimations().map((animation) => animation.finished));
  });
}

test.describe('two-factor-sign-in help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 1000 } });

  test('account menu, off, setup, recovery codes and status', async ({ page }, testInfo) => {
    const user = twoFactorUser('off', testInfo);
    await resetTwoFactorUser(page, user.userId);
    await page.goto('/account/login?ReturnUrl=%2Faccount%2Ftwo-factor');
    await enterPassword(page, user.email);
    await expect(page.getByRole('button', { name: 'Turn on' })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'off.png') });

    await page.getByRole('button', { name: 'Account menu' }).hover();
    await expect(page.getByRole('link', { name: 'My Account' })).toBeVisible();
    await waitForDropdownAnimation(page);
    await page.screenshot({ path: path.join(outDir, 'account-menu.png') });
    await page.mouse.move(0, 500);

    await page.getByRole('button', { name: 'Turn on' }).click();
    await expect(page.getByRole('heading', { name: 'Turn on two-factor sign-in' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'My Account' })).toBeHidden();
    await page.screenshot({ path: path.join(outDir, 'password.png') });
    await page.getByLabel('Password', { exact: true }).fill(MOCK_TWO_FACTOR_PASSWORD);
    await page.getByRole('button', { name: 'Continue' }).click();
    await expect(page.getByRole('img', { name: 'QR code for your authenticator app' })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'setup.png'), fullPage: true });

    await page.getByLabel('Code from your app').fill(MOCK_TWO_FACTOR_APP_CODE);
    await page.getByRole('button', { name: 'Turn on' }).click();
    await expect(page.getByRole('heading', { name: 'Save your recovery codes' })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'recovery-codes.png'), fullPage: true });

    await page.getByLabel('I have saved these codes').check();
    await page.reload();
    await expect(page.getByRole('heading', { name: 'Sign in again to finish' })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'status.png'), fullPage: true });

    await page.getByRole('button', { name: 'New codes' }).click();
    await expect(page.getByRole('heading', { name: 'Make new recovery codes' })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'new-codes.png'), fullPage: true });
    await page.getByRole('button', { name: 'Cancel' }).click();

    await page.getByRole('button', { name: 'Turn off', exact: true }).click();
    // The status view has a heading with the same words, so wait for the form's button.
    await expect(page.getByRole('button', { name: 'Turn off two-factor sign-in' })).toBeVisible();
    await page.screenshot({ path: path.join(outDir, 'turn-off.png'), fullPage: true });

    await resetTwoFactorUser(page, user.userId);
  });
});
