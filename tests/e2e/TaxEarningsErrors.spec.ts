import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';
import { MOCK_TAX_LIST_FAILS_YEAR } from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const LIST = `/tax-years/${MOCK_TAX_LIST_FAILS_YEAR}/earnings`;

// Fails the list of a year no other spec reads. The override is keyed by path alone, so the lock stops the three
// projects from clearing each other's.
useMockLock('tax-earnings-errors');

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
}

const earnings = (page: Page) => page.getByRole('region', { name: 'Earnings' });

test.describe('1099 Earnings failures', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/reset?path=${LIST}`);
  });

  test('a list that did not load can be asked for again, and the rest of the page still shows', async ({ page }) => {
    // A 4xx: a 5xx is retried for longer than an expect waits.
    await page.request.post(`${MOCK_API}/__mock/fail?path=${LIST}&status=400`);
    await gotoInteractive(page, `/management/tax/earnings?year=${MOCK_TAX_LIST_FAILS_YEAR}`);

    await expect(earnings(page).getByRole('alert')).toBeVisible();
    await expect(page.locator('.page-head p')).toContainText('No threshold set');
    await expect(page.getByRole('button', { name: /^Readiness: / })).toBeVisible();

    await page.request.post(`${MOCK_API}/__mock/reset?path=${LIST}`);
    await earnings(page).getByRole('button', { name: 'Try again' }).click();

    await expect(earnings(page).getByRole('alert')).toHaveCount(0);
    await expect(earnings(page).getByRole('table').getByRole('button')).toHaveCount(3);
  });
});
