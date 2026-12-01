import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';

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

  for (const [name, userId, text] of [
    ['nothing-waiting', 'sample-nothing-waiting', 'Nothing is waiting'],
    ['could-not-check', 'sample-cannot-check', 'Could not check Sample people'],
  ]) {
    test(name, async ({ page }) => {
      await page.request.post(`/__test/login?permissions=System.GetUsers,BackgroundJobs.ViewDashboard&userId=${userId}`);
      await page.goto('/management');
      await expect(page.getByText(text)).toBeVisible();
      await expect(page.locator('.work')).toHaveAttribute('aria-busy', 'false');

      await page.screenshot({ path: path.join(outDir, `${name}.png`) });
    });
  }

  test('grayed-out button', async ({ page }) => {
    await page.request.post('/__test/login?permissions=BackgroundJobs.ViewDashboard,Cache.Clear');
    await gotoInteractive(page, '/management/samples/tax');
    await expect(page.getByText('The sample payouts are not settled.')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'blocked-button.png') });
  });

  test('no access', async ({ page }) => {
    await page.goto('/management/nothing-here');
    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'no-access.png') });
  });
});

test.describe('management-portal help screenshots on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('menu', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,BackgroundJobs.ViewDashboard');
    await gotoInteractive(page, '/management');

    await page.getByRole('button', { name: 'Open menu' }).click();
    await expect(page.getByRole('button', { name: 'Close menu' })).toBeInViewport();
    await page.locator('#management-menu').evaluate(async (el) => {
      await Promise.all(el.getAnimations().map((animation) => animation.finished));
    });

    await page.screenshot({ path: path.join(outDir, 'phone-menu.png') });
  });
});
