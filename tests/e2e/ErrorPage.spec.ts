import { test, expect } from '@playwright/test';

import { gotoInteractive } from './blazor';

test('the error page keeps its title once its interactive parts have started', async ({ page }) => {
  await gotoInteractive(page, '/error?code=500');

  await expect(page.getByRole('heading', { name: 'Server Error' })).toBeVisible();
  await expect(page).toHaveTitle('Server Error - BowlNEBA');
});
