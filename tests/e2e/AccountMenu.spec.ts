import { test, expect } from '@playwright/test';

test.describe('Account menu (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('is not shown', async ({ page }) => {
    await page.goto('/');
    await page.waitForSelector('h1');
    await expect(page.locator('.account-menu')).toHaveCount(0);
  });
});

test.describe('Change Password menu item', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('is shown to a signed-in user with no permissions', async ({ page }) => {
    await page.request.post('/__test/login?permissions=');

    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    await expect(page.getByRole('link', { name: 'Change Password' })).toHaveAttribute('href', '/account/change-password');
  });
});

test.describe('Two-Factor Sign-In menu item', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('is shown to a signed-in user with no permissions', async ({ page }) => {
    await page.request.post('/__test/login?permissions=');

    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    await expect(page.getByRole('link', { name: 'Two-Factor Sign-In' })).toHaveAttribute('href', '/account/two-factor');
  });
});
