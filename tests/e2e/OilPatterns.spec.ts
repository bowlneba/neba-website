import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';

const VIEW = 'OilPatterns.View';
const LIST = '/management/oil-patterns';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const names = (page: Page) => page.locator('.patterns-table tbody tr td:first-child a');
const isPhone = (page: Page) => (page.viewportSize()?.width ?? 0) <= 767;

test.describe('Oil Patterns list', () => {
  test('lists patterns and keeps search, filters and sort after a reload', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    await expect(names(page)).toHaveText(['Badger', 'Cheetah', 'Typhoon']);

    await page.getByRole('button', { name: 'Distance' }).click();
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon', 'Badger']);

    await page.getByRole('slider', { name: 'Maximum distance' }).fill('45');
    await expect(page).toHaveURL(/maxLength=45/);
    await page.getByRole('searchbox', { name: 'Search by name' }).fill('h');
    await expect(page).toHaveURL(/search=h/);
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon']);

    await page.reload();

    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon']);
    await expect(page.getByRole('searchbox', { name: 'Search by name' })).toHaveValue('h');
    await expect(page.getByRole('slider', { name: 'Maximum distance' })).toHaveValue('45');

    await page.getByRole('button', { name: 'Clear filters' }).click();
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon', 'Badger']);
    await expect(page.getByRole('slider', { name: 'Maximum distance' })).toHaveValue('58');
  });

  test('moves a slider by keyboard', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    await expect(names(page)).toHaveCount(3);

    const lowest = page.getByRole('slider', { name: 'Minimum distance' });
    await lowest.focus();
    for (let step = 0; step < 6; step++) {
      await lowest.press('ArrowRight');
    }

    await expect(page).toHaveURL(/minLength=34/);
    await expect(names(page)).toHaveText(['Badger', 'Typhoon']);
  });

  test('shows three sort headers on a phone', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    test.skip(!isPhone(page), 'The phone layout only.');

    await expect(page.locator('.patterns-table th button:visible')).toHaveText(['Name', 'Distance', 'Volume']);
  });

  test('hides actions without permission', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);

    await expect(names(page)).toHaveCount(3);
    await expect(page.getByRole('link', { name: 'Add pattern' })).toHaveCount(0);
  });
});
