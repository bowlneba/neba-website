import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_TAX_SECOND_EARNER } from './mock-api/mock-api-server';

const PAGE = '/management/tax/earnings';

async function open(page: Page, permissions = 'Tax.ViewReadiness,Tax.VerifyTin', search = ''): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, `${PAGE}${search}`);
}

const query = (page: Page) => Object.fromEntries(new URL(page.url()).searchParams);
const table = (page: Page) => page.getByRole('region', { name: 'Earnings' }).getByRole('table');
const checkButton = (page: Page) => page.getByRole('button', { name: /^Check \d+ bowlers?$/ });

test.describe('1099 Earnings: TIN matching', () => {
  test('the TIN status filter and differences tab change rows and address, and survive a reload', async ({ page }) => {
    await open(page);

    await page.getByRole('combobox', { name: 'TIN status' }).selectOption('failed');
    await expect.poll(() => query(page)).toEqual({ year: '2026', tinStatus: 'failed' });
    await expect(table(page).locator('tbody tr')).toHaveCount(2);

    await page.getByRole('link', { name: /Differs from the Software \(2\)/ }).click();
    await expect.poll(() => query(page)).toEqual({ year: '2026', filter: 'differs' });
    await page.reload();
    await expect(page.getByRole('region', { name: 'Differs from the Software' }).locator('tbody tr')).toHaveCount(2);
  });

  test('a name opens the record and Back returns to the same filter', async ({ page }) => {
    await open(page, undefined, '?year=2026&tinStatus=failed');

    await table(page).getByRole('link').first().click();
    await expect(page).toHaveURL(/\/tax-record\//);
    await page.goBack();

    await expect.poll(() => query(page)).toEqual({ year: '2026', tinStatus: 'failed' });
  });

  test('the search opens someone not on the list', async ({ page }) => {
    await open(page);

    await page.getByRole('combobox', { name: 'Find a bowler' }).pressSequentially('Unlisted');
    await page.getByRole('option', { name: /Uma Unlisted/ }).click();

    await expect(page.getByRole('heading', { name: 'Unlisted, Uma' })).toBeVisible();
  });

  test('Check all states the threshold and count, then says checks are running', async ({ page }) => {
    await open(page);

    await checkButton(page).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('$2,000.00');
    await expect(dialog).toContainText(/\d+ bowlers? will be sent/);
    await dialog.getByRole('button', { name: /^Check \d+/ }).click();

    await expect(page.getByText('Checks are running.')).toBeVisible();
    await expect(checkButton(page)).toBeHidden();
  });

  test('without Tax.VerifyTin there is no check button', async ({ page }) => {
    await open(page, 'Tax.ViewReadiness');

    await expect(table(page).getByRole('link', { name: MOCK_TAX_SECOND_EARNER })).toBeVisible();
    await expect(checkButton(page)).toHaveCount(0);
  });
});

test.describe('1099 Earnings: check all refused', () => {
  // The year is this test's own, so the forced failure reaches no other spec.
  test('a 409 shows an alert and stays', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/tax-years/2025/tin-checks&status=409&detail=Already%20running.');
    await open(page, undefined, '?year=2025');

    await checkButton(page).click();
    await page.getByRole('dialog').getByRole('button', { name: /^Check \d+/ }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'Already running.' })).toBeVisible();
    expect(query(page)).toEqual({ year: '2025' });
  });
});
