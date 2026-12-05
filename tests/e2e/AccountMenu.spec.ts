import { test, expect } from '@playwright/test';

test.describe('Account menu (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('is not shown', async ({ page }) => {
    await page.goto('/');
    await page.waitForSelector('h1');
    await expect(page.locator('.account-menu')).toHaveCount(0);
  });
});

test.describe('My Account menu item', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('is shown to a signed-in user with no permissions', async ({ page }) => {
    await page.request.post('/__test/login?permissions=');

    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    await expect(page.getByRole('link', { name: 'My Account' })).toHaveAttribute('href', '/account');
  });
});
