import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';

useMockLock('system-tools');

test.describe.configure({ mode: 'serial' });

const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });
const confirm = (page: Page) => page.locator('.confirm-action-modal-confirm');

async function openPortal(page: Page, permissions: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, '/management');
}

test.describe('System tools', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  // A failed assertion earlier in a test can abort it before its own /__mock/reset call runs,
  // leaving the /cache override in place and breaking a later test - see CreateUser.spec.ts.
  test.afterEach(async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/reset?path=/cache');
  });

  test('someone with Clear Cache alone sees it under System, and nothing else there', async ({ page }) => {
    await openPortal(page, 'Cache.Clear');

    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['System']);
    await expect(menu(page).getByRole('button', { name: 'Clear Cache' })).toBeVisible();
    await expect(menu(page).getByRole('link')).toHaveText([/Home/]);
  });

  test('Clear Cache asks first, then clears', async ({ page }) => {
    await openPortal(page, 'Cache.Clear');

    await menu(page).getByRole('button', { name: 'Clear Cache' }).click();
    await expect(page.locator('.neba-toast-title')).toHaveCount(0);
    await confirm(page).click();

    await expect(page.locator('.neba-toast-title')).toContainText('Cache Cleared');
    await expect(confirm(page)).toHaveCount(0);
  });

  test('Cancel closes the question', async ({ page }) => {
    await openPortal(page, 'Cache.Clear');

    await menu(page).getByRole('button', { name: 'Clear Cache' }).click();
    await page.locator('.confirm-action-modal-cancel').click();

    await expect(confirm(page)).toHaveCount(0);
    await expect(page.locator('.neba-toast-title')).toHaveCount(0);
  });

  test('shows an error toast when the server returns a failure', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/cache&status=403');
    await openPortal(page, 'Cache.Clear');

    await menu(page).getByRole('button', { name: 'Clear Cache' }).click();
    await confirm(page).click();

    await expect(page.locator('.neba-toast-title')).toContainText('Cache Clear Failed');
    await expect(confirm(page)).toHaveCount(0);
  });

  test('a portal user without Cache.Clear sees no button', async ({ page }) => {
    await openPortal(page, 'System.GetUsers');

    await expect(menu(page).getByRole('link', { name: 'Users' })).toBeVisible();
    await expect(menu(page).getByRole('button', { name: 'Clear Cache' })).toHaveCount(0);
  });

  test('Escape in the question leaves the phone menu open', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await openPortal(page, 'Cache.Clear');

    await page.getByRole('button', { name: 'Open menu' }).click();
    await menu(page).getByRole('button', { name: 'Clear Cache' }).click();
    await expect(page.getByRole('dialog')).toBeFocused();
    await page.keyboard.press('Escape');

    await expect(confirm(page)).toHaveCount(0);
    await expect(menu(page).getByRole('button', { name: 'Clear Cache' })).toBeVisible();
  });

  test('works from the drawer on a phone', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await openPortal(page, 'Cache.Clear');

    await page.getByRole('button', { name: 'Open menu' }).click();
    await menu(page).getByRole('button', { name: 'Clear Cache' }).click();
    await confirm(page).click();

    await expect(page.locator('.neba-toast-title')).toContainText('Cache Cleared');
  });
});
