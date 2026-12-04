import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { useMockLock } from '../mock-lock';
import { MOCK_ADDRESS_VIEW_BOWLER_ID } from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/management-portal.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'management-portal');
const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Bowlers.ViewAddresses,BowlingCenters.ViewCenters';

useMockLock('bowler-address-counts');

async function waitForDropdownAnimation(page: Page): Promise<void> {
  await page.locator('.account-dropdown').evaluate(async (el) => {
    await Promise.all(el.getAnimations().map((animation) => animation.finished));
  });
}

test.describe('management-portal help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  test('account menu + home', async ({ page }) => {
    await page.request.post(`/__test/login?permissions=${PERMISSIONS},System.GetUsers`);
    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    const link = page.locator('.account-dropdown').getByRole('link', { name: 'Management' });
    await expect(link).toBeVisible();
    await waitForDropdownAnimation(page);

    await page.screenshot({ path: path.join(outDir, 'account-menu.png') });

    await link.click();
    await expect(page.getByText('bowler addresses are not verified')).toBeVisible();
    await expect(page.getByText(/accepted/)).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'home.png') });
  });

  test('system tools', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,Cache.Clear');
    await gotoInteractive(page, '/management');

    await page.screenshot({ path: path.join(outDir, 'system.png') });

    await page.getByRole('button', { name: 'Clear Cache' }).click();
    await expect(page.locator('.confirm-action-modal-confirm')).toBeVisible();

    // The dialog fades in; capture it once that has finished.
    await page.evaluate(async () => {
      await Promise.all(document.getAnimations().map((animation) => animation.finished));
    });

    await page.screenshot({ path: path.join(outDir, 'clear-cache.png') });
  });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/bowler-addresses/counts/reset`);
    await page.request.post(`${MOCK_API}/__mock/reset?path=/bowlers/addresses/counts`);
  });

  for (const [name, setUp, text] of [
    ['nothing-waiting', '/__mock/bowler-addresses/counts?unverified=0&notSent=0', 'Nothing is waiting'],
    ['could-not-check', '/__mock/fail?path=/bowlers/addresses/counts&status=400', 'Could not check Addresses'],
  ]) {
    test(name, async ({ page }) => {
      await page.request.post(`${MOCK_API}${setUp}`);
      await page.goto('/management');
      await expect(page.getByText(text)).toBeVisible();
      await expect(page.locator('.work')).toHaveAttribute('aria-busy', 'false');

      await page.screenshot({ path: path.join(outDir, `${name}.png`) });
    });
  }

  test('grayed-out button', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses');
    await gotoInteractive(page, `/management/bowlers/addresses?filter=all&bowler=${MOCK_ADDRESS_VIEW_BOWLER_ID}`);
    await page.getByRole('searchbox', { name: 'Search by name' }).pressSequentially('w');
    await expect(page.locator('a.list-row').filter({ hasText: 'Filler' })).toHaveCount(0);
    await page.getByRole('button', { name: 'Look up' }).click();
    await expect(page.getByText('Choose a match, or keep what you typed.')).toBeVisible();
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();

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
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
    await gotoInteractive(page, '/management');

    await page.getByRole('button', { name: 'Open menu' }).click();
    await expect(page.getByRole('button', { name: 'Close menu' })).toBeInViewport();
    await page.locator('#management-menu').evaluate(async (el) => {
      await Promise.all(el.getAnimations().map((animation) => animation.finished));
    });

    await page.screenshot({ path: path.join(outDir, 'phone-menu.png') });
  });
});
