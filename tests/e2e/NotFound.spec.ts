import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';

test('the not-found page keeps its title once its interactive parts have started', async ({ page }) => {
  await gotoInteractive(page, '/nothing-here-at-all');

  await expect(page.getByRole('heading', { name: 'Page Not Found' })).toBeVisible();
  await expect(page).toHaveTitle('Page Not Found - BowlNEBA');
});
