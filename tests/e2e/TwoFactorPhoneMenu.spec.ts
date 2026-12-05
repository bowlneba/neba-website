import { test, expect } from '@playwright/test';

import { enterPassword, resetTwoFactorUser, twoFactorUser } from './fixtures/two-factor-sign-in';
import { useMockLock } from './mock-lock';

// Shared with the other two-factor specs: all of them change the same mock users.
useMockLock('two-factor');

test.describe('Phone menu account links', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('a signed-in user with no staff permissions reaches Two-Factor Sign-In through My Account on a phone', async ({ page }, testInfo) => {
    const user = twoFactorUser('off', testInfo);
    await resetTwoFactorUser(page, user.userId);
    // A real sign-in: the page asks the API for the user's status, which needs a token.
    await page.goto('/account/login');
    await enterPassword(page, user.email);
    await expect(page).toHaveURL(/\/$/);

    // The menu button works once the menu's script is wired, so press it until the menu opens.
    const link = page.getByRole('link', { name: 'My Account' });
    await expect(async () => {
      if (!(await link.isVisible())) {
        await page.getByRole('button', { name: 'Toggle navigation menu' }).click();
      }
      await expect(link).toBeVisible({ timeout: 1000 });
    }).toPass({ timeout: 15000 });
    await link.click();
    await page.getByRole('link', { name: 'Set up two-factor' }).click();

    await expect(page).toHaveURL(/\/account\/two-factor\?action=turn-on$/);
    await expect(page.getByLabel(/^Password\s*\(required\)$/)).toBeVisible();
  });
});
