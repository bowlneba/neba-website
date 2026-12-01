import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

/**
 * Generates the screenshots embedded in docs/help/management-portal.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'management-portal');

async function waitForDropdownAnimation(page: Page): Promise<void> {
  await page.locator('.account-dropdown').evaluate(async (el) => {
    await Promise.all(el.getAnimations().map((animation) => animation.finished));
  });
}

test.describe('management-portal help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,BackgroundJobs.ViewDashboard');
  });

  test('account menu + home', async ({ page }) => {
    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    const link = page.locator('.account-dropdown').getByRole('link', { name: 'Management' });
    await expect(link).toBeVisible();
    await waitForDropdownAnimation(page);

    await page.screenshot({ path: path.join(outDir, 'account-menu.png') });

    await link.click();
    await expect(page.getByText('sample people need verification')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'home.png') });
  });
});
